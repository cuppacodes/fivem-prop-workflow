# fivem-prop-workflow

Props for FiveM / GTA V Enhanced: find and reuse vanilla props first (a bundled CodeWalker.Core tool, mapscan), make a custom prop (ydr / yft, texture dictionary, ytyp archetype, collision), place, spawn or remove props, and a build-from-code method with automated model audits. Values are measured on vanilla game files.

It is packaged as a [Claude Code](https://claude.com/claude-code) skill: [SKILL.md](SKILL.md) is the full manual, and
it reads fine as a plain guide too.

## Install

```bash
git clone https://github.com/cuppacodes/fivem-prop-workflow ~/.claude/skills/fivem-prop-workflow
```

The skill folder must be named `fivem-prop-workflow`.

## Companion skills

For sound effects and FiveM audio setup see [sound-design](https://github.com/cuppacodes/sound-design).

These skills point at each other by name; install the ones you need:

- [blender](https://github.com/cuppacodes/blender-skill)
- [fivem-vehicle-workflow](https://github.com/cuppacodes/fivem-vehicle-workflow)
- Rivo MLO (the Rivo Toolkit skill, when installed beside this one) for Rivo interiors

Rockstar's way is the default: check a vanilla asset instead of guessing. Keep game dumps out of repos (they are
Rockstar's data).

## License

GPL-3.0-or-later. See [LICENSE](LICENSE).
