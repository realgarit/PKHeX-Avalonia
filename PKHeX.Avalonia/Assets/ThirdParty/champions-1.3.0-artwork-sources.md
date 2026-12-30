These Champions 1.3.0 Pokémon and item game-artwork PNGs were mirrored unchanged
from upstream [kwsch/PKHeX](https://github.com/kwsch/PKHeX) commit
`e5ef2d94a8764d789ce2663474e8dfb3b6afa630` ("Add Champions 1.3.0 assets") under
`PKHeX.Drawing.PokeSprite/Resources/img/`.

They are Pokémon game artwork, separate from this project's software license.
Pokémon names, characters, and artwork remain the property of Nintendo,
Creatures Inc., GAME FREAK inc., and The Pokémon Company.

## Summary of mirrored files

Of the 978 artwork PNGs touched in upstream commit `e5ef2d9`, 417 shiny sprites
were already byte-identical in this repository and 561 files were updated or added:

| Asset folder | Updated | Added | Already identical |
| --- | ---: | ---: | ---: |
| `PKHeX.Avalonia/Assets/Images/Artwork Pokemon Sprites/` | 483 | 0 | 0 |
| `PKHeX.Avalonia/Assets/Images/Artwork Shiny Sprites/` | 1 | 65 | 417 |
| `PKHeX.Avalonia/Assets/Images/Artwork Items/` | 12 | 0 | 0 |

## Item sprite resolution note

`SpriteLoader.GetItemSprite` prefers classic `Big Items/bitem_<id>.png` sprites
and falls back to `Artwork Items/aitem_<id>.png` when no classic sprite exists.
Among the 12 updated `Artwork Items` PNGs:

- Active artwork fallbacks (no `bitem_<id>.png`): `aitem_1883.png`, `aitem_2567.png`, `aitem_2649.png`.
- Shadowed by existing `Big Items` sprites (kept in sync with upstream): `aitem_220.png`, `aitem_272.png`, `aitem_273.png`, `aitem_297.png`, `aitem_639.png`, `aitem_640.png`, `aitem_684.png`, `aitem_685.png`, `aitem_846.png`.
