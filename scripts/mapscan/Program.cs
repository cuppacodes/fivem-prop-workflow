// mapscan: find vanilla map entities near a point, and convert CodeWalker XML <-> GTA V binaries.
// USAGE (game modes load the whole game, slow; xml2bin/bin2xml need no game and no keys):
//  mapscan <outdir> near <x> <y> <radius>     -> entities.txt + ymap xmls
//  mapscan <outdir> prefix <p> [<p>...]       -> list files by name prefix, ymap/ytyp to xml
//  mapscan <outdir> arch <name> [<name> ...]  -> archetype info + ytyp xmls
//  mapscan <outdir> find <substr> [<substr> ...] -> found.txt: every archetype whose name contains a substring (name, bbMin, bbMax, size, txd, dd, ytyp), deduped by name
//  mapscan <outdir> texindex                  -> tex_index.tsv: every texture (name, w, h, format, ytd path), to grep offline
//  mapscan <outdir> mats                     -> materials.txt: collision material id -> name (ybn XML <Type value>)
//  mapscan <outdir> export <filename> [...]   -> ydr/ydd/ytd/ybn/ymap/ytyp/ynd (traffic paths)/ynv (walking map) to CodeWalker XML (by game file name)
//  mapscan xml2bin <in.xml|dir> <out file|dir> -> XML to binary; format from name (.ydr.xml .ybn.xml .ymap.xml .ytyp.xml
//        .ytd.xml .ydd.xml .yft.xml .ymf.xml ...); dds read from <xmldir>/<name>/ or, if absent, beside the xml. Dir in -> every *.xml.
//  mapscan bin2xml <in file|dir> <out dir>    -> binary (ydr ydd yft ybn ytd ymap ytyp ynd ynv ymf) to <out>/<name>.<ext>.xml; dds go to <out>/<name>/
//        (names missing from the game's hash tables come out as hash_XXXXXXXX)
using CodeWalker.GameFiles;
using SharpDX;
using System.Text;
using System.Xml;
if (args[0] == "xml2bin" || args[0] == "bin2xml") { Convert(args[0] == "xml2bin", args[1], args[2]); return; }
var gta = Environment.GetEnvironmentVariable("GTA5_DIR") ?? throw new Exception("set GTA5_DIR to the GTA V install folder");
var outd = args[0]; var mode = args[1];
Directory.CreateDirectory(outd);
// Enhanced (gen9) is read in gen9 mode; Legacy otherwise
bool gen9 = File.Exists(Path.Combine(gta, "GTA5_Enhanced.exe"));
GTA5Keys.LoadFromPath(gta, gen9, null);
var m = new RpfManager();
m.Init(gta, gen9, s => { }, s => Console.Error.WriteLine(s), false, true);
var sb = new StringBuilder();
string H(MetaHash h) { var s = JenkIndex.GetString(h); return string.IsNullOrEmpty(s) ? "0x" + h.Hash.ToString("X8") : s; }
IEnumerable<RpfEntry> All() { foreach (var rpf in m.AllRpfs) if (rpf.AllEntries != null) foreach (var e in rpf.AllEntries) yield return e; }

if (mode == "near") {
    float px = float.Parse(args[2]), py = float.Parse(args[3]), r = float.Parse(args[4]);
    foreach (var e in All()) {
        if (!e.Name.EndsWith(".ymap", StringComparison.OrdinalIgnoreCase)) continue;
        YmapFile y; try { y = m.GetFile<YmapFile>(e); } catch { continue; }
        if (y?.AllEntities == null && y?.CMloInstanceDefs == null) continue;
        var md = y._CMapData;
        if (md.entitiesExtentsMax.X < px - r || md.entitiesExtentsMin.X > px + r || md.entitiesExtentsMax.Y < py - r || md.entitiesExtentsMin.Y > py + r) continue;
        bool any = false;
        foreach (var ent in y.AllEntities ?? Array.Empty<YmapEntityDef>()) {
            var c = ent._CEntityDef; var p = c.position;
            if ((p.X - px) * (p.X - px) + (p.Y - py) * (p.Y - py) > r * r) continue;
            any = true;
            sb.AppendLine($"{e.Path}\t{H(c.archetypeName)}\tpos={p.X:F3},{p.Y:F3},{p.Z:F3}\trot={c.rotation.X:F4},{c.rotation.Y:F4},{c.rotation.Z:F4},{c.rotation.W:F4}\tlod={c.lodLevel}\tlodDist={c.lodDist}\tparent={c.parentIndex}\tflags={c.flags}\tmlo={ent.IsMlo}");
        }
        if (any) {
            var xml = MetaXml.GetXml(y, out var fn);
            File.WriteAllText(Path.Combine(outd, e.Name + ".xml"), xml);
        }
    }
    File.WriteAllText(Path.Combine(outd, "entities.txt"), sb.ToString());
    Console.WriteLine(sb.ToString());
}
else if (mode == "prefix") {
    // every file whose name starts with one of the prefixes: ymap/ytyp -> xml (all versions, path-tagged), others listed
    var pre = args.Skip(2).Select(a => a.ToLower()).ToArray();
    foreach (var e in All()) {
        var n = e.Name.ToLower();
        if (!pre.Any(p => n.StartsWith(p))) continue;
        sb.AppendLine(e.Path);
        var tag = e.Path.Contains("patchday27ng") ? "p27_" : e.Path.Contains("mpheist") ? "heist_" : e.Path.StartsWith("x64") ? "base_" : null;
        if (tag == null) continue;
        try {
            if (n.EndsWith(".ymap")) File.WriteAllText(Path.Combine(outd, tag + n + ".xml"), MetaXml.GetXml(m.GetFile<YmapFile>(e), out var f1));
            else if (n.EndsWith(".ytyp")) File.WriteAllText(Path.Combine(outd, tag + n + ".xml"), MetaXml.GetXml(m.GetFile<YtypFile>(e), out var f2));
        } catch (Exception ex) { sb.AppendLine("  ERROR " + ex.Message); }
    }
    File.WriteAllText(Path.Combine(outd, "files.txt"), sb.ToString());
    Console.WriteLine(sb.ToString());
}
else if (mode == "arch") {
    var want = args.Skip(2).Select(a => a.ToLower()).ToHashSet();
    foreach (var e in All()) {
        if (!e.Name.EndsWith(".ytyp", StringComparison.OrdinalIgnoreCase)) continue;
        YtypFile t; try { t = m.GetFile<YtypFile>(e); } catch { continue; }
        if (t?.AllArchetypes == null) continue;
        bool any = false;
        foreach (var a in t.AllArchetypes) {
            var b = a._BaseArchetypeDef; var n = H(b.name).ToLower();
            if (!want.Contains(n)) continue;
            any = true;
            sb.AppendLine($"{e.Path}\t{n}\ttype={a.GetType().Name}\ttxd={H(b.textureDictionary)}\tdd={H(b.drawableDictionary)}\tphys={H(b.physicsDictionary)}\tbbMin={b.bbMin}\tbbMax={b.bbMax}\tlodDist={b.lodDist}\tflags={b.flags}\tasset={b.assetType}");
        }
        if (any) File.WriteAllText(Path.Combine(outd, e.Name + ".xml"), MetaXml.GetXml(t, out var fn));
    }
    File.WriteAllText(Path.Combine(outd, "archetypes.txt"), sb.ToString());
    Console.WriteLine(sb.ToString());
}
else if (mode == "find") {
    var subs = args.Skip(2).Select(a => a.ToLower()).ToArray();
    var seen = new HashSet<string>();
    foreach (var e in All()) {
        if (!e.Name.EndsWith(".ytyp", StringComparison.OrdinalIgnoreCase)) continue;
        YtypFile t; try { t = m.GetFile<YtypFile>(e); } catch { continue; }
        if (t?.AllArchetypes == null) continue;
        foreach (var a in t.AllArchetypes) {
            var b = a._BaseArchetypeDef; var n = H(b.name).ToLower();
            if (!subs.Any(x => n.Contains(x)) || !seen.Add(n)) continue;
            var sz = b.bbMax - b.bbMin;
            sb.AppendLine($"{n}\tbbMin={b.bbMin}\tbbMax={b.bbMax}\tsize={sz.X:F2}x{sz.Y:F2}x{sz.Z:F2}\ttxd={H(b.textureDictionary)}\tdd={H(b.drawableDictionary)}\t{e.Path}");
        }
    }
    File.WriteAllText(Path.Combine(outd, "found.txt"), sb.ToString());
    Console.WriteLine(seen.Count + " archetypes");
}
else if (mode == "export") {
    var want = args.Skip(2).Select(a => a.ToLower()).ToHashSet();
    var done = new HashSet<string>();
    // rank sources so the newest copy wins: patchday dlcs > update.rpf > base
    int Rank(string p) { var mm = System.Text.RegularExpressions.Regex.Match(p, @"patchday(\d+)"); return mm.Success ? 100 + int.Parse(mm.Groups[1].Value) : p.StartsWith("update") ? 50 : 0; }
    var best = All().Where(e => want.Contains(e.Name.ToLower())).GroupBy(e => e.Name.ToLower()).Select(g => g.OrderByDescending(e => Rank(e.Path)).First()).ToList();
    foreach (var e in best) {
        var n = e.Name.ToLower();
        var sub = Path.Combine(outd, n); Directory.CreateDirectory(sub);
        try {
            string xml = null, fn = n;
            if (n.EndsWith(".ydr")) xml = YdrXml.GetXml(m.GetFile<YdrFile>(e), sub);
            else if (n.EndsWith(".ydd")) xml = YddXml.GetXml(m.GetFile<YddFile>(e), sub);
            else if (n.EndsWith(".ytd")) xml = YtdXml.GetXml(m.GetFile<YtdFile>(e), sub);
            else if (n.EndsWith(".yft")) xml = YftXml.GetXml(m.GetFile<YftFile>(e), sub);
            else if (n.EndsWith(".ybn")) xml = YbnXml.GetXml(m.GetFile<YbnFile>(e));
            else if (n.EndsWith(".ymap")) xml = MetaXml.GetXml(m.GetFile<YmapFile>(e), out fn);
            else if (n.EndsWith(".ytyp")) xml = MetaXml.GetXml(m.GetFile<YtypFile>(e), out fn);
            else if (n.EndsWith(".ynd")) xml = YndXml.GetXml(m.GetFile<YndFile>(e));
            else if (n.EndsWith(".ynv")) xml = YnvXml.GetXml(m.GetFile<YnvFile>(e));
            File.WriteAllText(Path.Combine(sub, n + ".xml"), xml);
            done.Add(n);
            Console.WriteLine("wrote " + e.Path);
        } catch (Exception ex) { Console.WriteLine(e.Path + " ERROR " + ex.Message); }
    }
    foreach (var w in want.Except(done)) Console.WriteLine("NOT FOUND " + w);
}
else if (mode == "mats") {
    // collision material ids (the numbers in ybn XML <Type value>) -> names, from the game's materials.dat
    // same parse as CodeWalker's BoundsMaterialTypes: data lines (20+ chars, 10+ fields, not #) in file order = the id
    var txt = m.GetFileUTF8Text("update\\update.rpf\\common\\data\\materials\\materials.dat") ?? m.GetFileUTF8Text("common.rpf\\data\\materials\\materials.dat");
    int id = 0;
    foreach (var line in txt.Split('\n').Skip(1)) {
        if (line.Length < 20 || line[0] == '#') continue;
        var parts = line.Split(new[] { '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 10) continue;
        sb.AppendLine($"{id++}\t{parts[0]}");
    }
    File.WriteAllText(Path.Combine(outd, "materials.txt"), sb.ToString());
    Console.WriteLine(sb.ToString());
}
else if (mode == "texindex") {
    // every texture in every .ytd: tex_index.tsv (name, width, height, format, ytd path), for offline searching
    foreach (var e in All()) {
        if (!e.Name.EndsWith(".ytd", StringComparison.OrdinalIgnoreCase)) continue;
        YtdFile y; try { y = m.GetFile<YtdFile>(e); } catch { continue; }
        foreach (var t in y?.TextureDict?.Textures?.data_items ?? Array.Empty<Texture>())
            sb.AppendLine($"{t.Name?.ToLower()}\t{t.Width}\t{t.Height}\t{t.Format}\t{e.Path}");
    }
    File.WriteAllText(Path.Combine(outd, "tex_index.tsv"), sb.ToString());
    Console.WriteLine("wrote " + Path.Combine(outd, "tex_index.tsv"));
}
else if (mode == "tex") {
    // every .ytd holding one of the named textures: tex.txt lists ytd path per texture; the first copy found goes to <outd>/<name>.dds
    var want = args.Skip(2).Select(a => a.ToLower()).ToHashSet();
    var got = new HashSet<string>();
    foreach (var e in All()) {
        if (!e.Name.EndsWith(".ytd", StringComparison.OrdinalIgnoreCase)) continue;
        YtdFile y; try { y = m.GetFile<YtdFile>(e); } catch { continue; }
        foreach (var t in y?.TextureDict?.Textures?.data_items ?? Array.Empty<Texture>()) {
            var n = t.Name?.ToLower(); if (n == null || !want.Contains(n)) continue;
            sb.AppendLine($"{n}\t{e.Path}");
            if (got.Add(n)) File.WriteAllBytes(Path.Combine(outd, n + ".dds"), CodeWalker.Utils.DDSIO.GetDDSFile(t));
        }
    }
    File.WriteAllText(Path.Combine(outd, "tex.txt"), sb.ToString());
    Console.WriteLine(sb.ToString());
    foreach (var w in want.Except(got)) Console.WriteLine("NOT FOUND " + w);
}

// ---- xml2bin / bin2xml (no game needed) ----
static void Convert(bool toBin, string input, string output)
{
    var files = Directory.Exists(input) ? Directory.GetFiles(input, toBin ? "*.xml" : "*.*").OrderBy(f => f).ToArray() : new[] { input };
    bool batch = Directory.Exists(input);
    if (!toBin || batch) Directory.CreateDirectory(output); else Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
    int ok = 0, bad = 0;
    foreach (var f in files)
    {
        try
        {
            if (toBin) { XmlToBin(f, batch ? null : output, output); }
            else BinToXml(f, output);
            ok++; Console.WriteLine("ok   " + f);
        }
        catch (Exception ex) { bad++; Console.WriteLine("FAIL " + f + ": " + ex.Message); }
    }
    Console.WriteLine($"{ok} ok, {bad} failed");
    if (bad > 0) Environment.ExitCode = 1;
}

static void XmlToBin(string xmlPath, string outFile, string outDir)
{
    var name = Path.GetFileName(xmlPath).ToLowerInvariant();
    var fmt = XmlMeta.GetXMLFormat(name, out var trim);
    if (fmt == MetaFormat.XML) throw new Exception("unknown format for " + name);
    var baseName = Path.GetFileName(xmlPath).Substring(0, Path.GetFileName(xmlPath).Length - trim);
    // CodeWalker looks for dds in <dir>/<name-without-ext>/; also accept dds sitting beside the xml
    var dir = Path.GetDirectoryName(Path.GetFullPath(xmlPath));
    var folder = Path.Combine(dir, Path.GetFileNameWithoutExtension(baseName));
    if (!Directory.Exists(folder)) folder = dir;
    var doc = new XmlDocument(); doc.LoadXml(File.ReadAllText(xmlPath));
    // CodeWalker exports a shader parameter it has no name for as a number, then hashes that number as text on import
    foreach (XmlElement p in doc.SelectNodes("//Shaders/Item/Parameters/Item"))
        if (uint.TryParse(p.GetAttribute("name"), out var h)) p.SetAttribute("name", "hash_" + h.ToString("X8"));
    var data = XmlMeta.GetData(doc, fmt, folder);
    if (data == null) throw new Exception("schema not supported / empty result");
    File.WriteAllBytes(outFile ?? Path.Combine(outDir, baseName), data);
}

static void BinToXml(string path, string outDir)
{
    var fn = Path.GetFileName(path); var n = fn.ToLowerInvariant();
    var data = File.ReadAllBytes(path);
    var tex = Path.Combine(outDir, Path.GetFileNameWithoutExtension(fn));
    string xml;
    // Enhanced and Legacy models differ only in the header's version; read in the wrong mode they come out empty, without an error
    int ver = data.Length > 8 ? BitConverter.ToInt32(data, 4) : 0;
    RpfManager.IsGen9 = ((n.EndsWith(".ydr") || n.EndsWith(".ydd")) && ver == 159) || (n.EndsWith(".yft") && ver == 171) || (n.EndsWith(".ytd") && ver == 5);
    if (n.EndsWith(".ydr")) { var o = RpfFile.GetResourceFile<YdrFile>(data); xml = YdrXml.GetXml(o, tex); }
    else if (n.EndsWith(".ydd")) { var o = RpfFile.GetResourceFile<YddFile>(data); xml = YddXml.GetXml(o, tex); }
    else if (n.EndsWith(".yft")) { var o = RpfFile.GetResourceFile<YftFile>(data); xml = YftXml.GetXml(o, tex); }
    else if (n.EndsWith(".ytd")) { var o = RpfFile.GetResourceFile<YtdFile>(data); xml = YtdXml.GetXml(o, tex); }
    else if (n.EndsWith(".ybn")) { var o = RpfFile.GetResourceFile<YbnFile>(data); xml = YbnXml.GetXml(o); }
    else if (n.EndsWith(".ymap")) { var o = RpfFile.GetResourceFile<YmapFile>(data); xml = MetaXml.GetXml(o, out _); }
    else if (n.EndsWith(".ytyp")) { var o = RpfFile.GetResourceFile<YtypFile>(data); xml = MetaXml.GetXml(o, out _); }
    else if (n.EndsWith(".ynd")) { var o = RpfFile.GetResourceFile<YndFile>(data); xml = YndXml.GetXml(o); }
    else if (n.EndsWith(".ynv")) { var o = RpfFile.GetResourceFile<YnvFile>(data); xml = YnvXml.GetXml(o); }
    else if (n.EndsWith(".ymf")) { YmfFile o; if (data.Length > 4 && data[0] == (byte)'P' && data[1] == (byte)'S') { o = new YmfFile(); o.Load(data, new RpfBinaryFileEntry { Name = n }); } else o = RpfFile.GetResourceFile<YmfFile>(data); /* plain PSO (PSIN) or resource */ xml = MetaXml.GetXml(o, out _); }
    else throw new Exception("unsupported extension " + fn);
    File.WriteAllText(Path.Combine(outDir, fn + ".xml"), xml);
}
