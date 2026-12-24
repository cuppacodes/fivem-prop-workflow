"""Finds grass-batch plants placed as single props in map files. In GTA V Enhanced such a prop is not drawn, and a map with
them crashed the client in the graphics driver when it came into range a second time.

  py batch_props.py <mapscan.exe> <folder>...     looks at every .ymap and .ytyp below the folders, read only; exit 1 = found
  py batch_props.py --selftest

NAMES: the plant props of the game whose model has the shader `grass_batch` (read from the game files, Dec 2026: all
h4_prop_*, prop_* and proc_* plants). A custom or newer model is not in it: export it with mapscan and look for <Name>grass_batch</Name>.
Inside a GrassInstanceList of a .ymap these models are right; only entities are reported."""
import collections, os, re, shutil, subprocess, sys, tempfile, xml.etree.ElementTree as ET

NAMES = """
h4_prop_bush_buddleia_low_01 h4_prop_bush_ear_aa h4_prop_bush_ear_ab h4_prop_bush_fern_low_01
h4_prop_bush_fern_tall_cc h4_prop_bush_mang_ad h4_prop_bush_mang_low_aa h4_prop_bush_mang_low_ab
h4_prop_bush_seagrape_low_01 h4_prop_grass_med_01 h4_prop_grass_tropical_lush_01 h4_prop_grass_wiregrass_01
h4_prop_weed_groundcover_01 proc_brittlebush_01 proc_desert_sage_01 proc_dry_plants_01 proc_drygrasses01
proc_drygrasses01b proc_drygrassfronds01 proc_dryplantsgrass_01 proc_dryplantsgrass_02 proc_forest_grass01
proc_forest_ivy_01 proc_grassdandelion01 proc_grasses01 proc_grasses01b proc_grassfronds01 proc_grassplantmix_01
proc_grassplantmix_02 proc_indian_pbrush_01 proc_leafybush_01 proc_leafyplant_01 proc_lizardtail_01 proc_lupins_01
proc_meadowmix_01 proc_meadowpoppy_01 proc_sage_01 proc_scrub_bush01 proc_sml_reeds_01 proc_sml_reeds_01b
proc_sml_reeds_01c proc_wildquinine prop_dandy_b prop_fernba prop_fernbb prop_flowerweed_005_a prop_grass_001_a
prop_grass_ca prop_grass_da prop_log_aa prop_log_ab prop_log_ac prop_log_ad prop_log_ae prop_log_af prop_tall_grass_ba
prop_weed_001_aa prop_weed_002_ba
""".split()


def joaat(s):
    h = 0
    for c in s.lower().encode():
        h = (h + c) & 0xFFFFFFFF; h = (h + (h << 10)) & 0xFFFFFFFF; h ^= h >> 6
    h = (h + (h << 3)) & 0xFFFFFFFF; h ^= h >> 11
    return (h + (h << 15)) & 0xFFFFFFFF


KNOWN = {joaat(n): n for n in NAMES}


def found(root):
    """{plant: count} of the single props in one converted map or type file."""
    keys = [(e.findtext('archetypeName') or '').strip().lower() for box in root.iter('entities') for e in box.findall('Item')]
    keys = [int(k[5:], 16) if re.fullmatch(r'hash_[0-9a-f]{8}', k) else joaat(k) for k in keys]
    return collections.Counter(KNOWN[k] for k in keys if k in KNOWN)


def main(mapscan, folders):
    work = tempfile.mkdtemp(prefix='batch_props_'); src = {}; hits = lost = 0
    try:
        os.mkdir(work + '/in')
        for folder in folders:
            assert os.path.isdir(folder), 'no such folder: ' + folder
            for d, sub, files in os.walk(folder):
                sub[:] = [s for s in sub if s not in ('.git', 'node_modules')]
                for f in files:
                    if f.lower().endswith(('.ymap', '.ytyp')): n = f'{len(src)}__{f.lower()}'; src[n] = os.path.join(d, f); shutil.copy(src[n], f'{work}/in/{n}')
        if src: subprocess.run([mapscan, 'bin2xml', work + '/in', work + '/out'], capture_output=True)
        for n, path in src.items():
            x = f'{work}/out/{n}.xml'
            if not os.path.exists(x): lost += 1; print('NOT READ', path); continue
            c = found(ET.parse(x).getroot())
            if c: hits += 1; print('FOUND', path, sum(c.values()), dict(c))
    finally: shutil.rmtree(work, ignore_errors=True)
    print(len(src), 'files,', hits, 'with such plants,', lost, 'not read'); return bool(hits or lost)


def selftest():
    r = ET.fromstring('<CMapData><entities><Item><archetypeName>prop_grass_ca</archetypeName></Item><Item><archetypeName>hash_%08X</archetypeName></Item><Item><archetypeName>prop_bench_01a</archetypeName></Item></entities>'
                      '<GrassInstanceList><Item><archetypeName>prop_grass_ca</archetypeName></Item></GrassInstanceList></CMapData>' % joaat('proc_sage_01'))
    assert found(r) == {'prop_grass_ca': 1, 'proc_sage_01': 1}; print('selftest ok')


if __name__ == '__main__':
    if sys.argv[1:] == ['--selftest']: selftest()
    elif len(sys.argv) < 3: sys.exit(__doc__)
    else: sys.exit(main(sys.argv[1], sys.argv[2:]))
