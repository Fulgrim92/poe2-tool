# Ember Guide 6   /   Shadow guide

## Research and design decisions

The goal is to answer “what should I do next?” at the point where a decision happens. The always-visible surface stays small. A short-lived guide appears over the matching menu. Gear planning and trade results live in the book so that combat stays clear.

| Evidence | Decision |
| --- | --- |
| [GGG developer rules](https://www.pathofexile.com/developer/docs) | One screenshot per manual key press. Every paste needs a separate deliberate click. Leave every sale, purchase and passive allocation to the player. No internal API access, credentials, memory reads or game file changes for detection. |
| [PoE 2 regex](https://mobalytics.gg/poe-2/guides/regex) | Use the game's Ctrl+F search and short English patterns. Show the actionable strip only with purchase evidence. |
| [Exiled Exchange 2](https://github.com/Kvan7/Exiled-Exchange-2) | Start from an explicitly copied item. Show the comparison criteria. Separate advertised prices from local build fit. |
| [Path of Building 2](https://github.com/PathOfBuildingCommunity/PathOfBuilding-PoE2/tree/dev/src/Classes) | Use the same public browser link format as the unauthenticated trade planner, with a URL-safe gzip query. Check slot, level, price and explicit stat identifiers against TradeHelpers, TradeQueryGenerator and [TradeSiteStats](https://github.com/PathOfBuildingCommunity/PathOfBuilding-PoE2/blob/dev/src/Data/TradeSiteStats.lua). |
| [Caliath build](https://mobalytics.gg/poe-2/profile/stone-shield-jtunq9/builds/87510d85-bad1-4c12-8e3f-fcf644249130) and [PoB](https://pobb.in/X3HMlmA71pA5) | Use the ten bundled plans. Keep the Spark switch, caster levels, fast boots, shield transition and later mana priorities visible in recommendations. |

## Interaction

1. Enable menu assistance from the left rail. P, G and I each request a single delayed inspection. Ctrl+F requests a vendor check. Keep Ctrl+Alt+I as the explicit refresh after panning, changing tabs, opening Gemcutting or hovering a tooltip. Ignore held keys, ambiguous matches and stale replies.
2. On the passive tree, mark the next visible connected point in gold and up to two planned follow-ups in order. Never assume a hidden bridge or assign a point. Use the book for the entire route.
3. On Skills, mark the most useful available gem. On Gemcutting, use recent Skills evidence to prefer missing links. On item tooltips, outline matching modifier rows. Apply the level, gold reserve and pinned gear checks before recommending a vendor offer.
4. Ctrl+F focuses the vendor field. Offer three searches with the build priority first. A purchase header and supporting shopping evidence are required. The player chooses the button. The strip expires on focus loss, cancel, expiry or another inspection.
5. For selling, show a conservative review verdict for a copied item. Protect valuable and ambiguous cases. A low score says little about another build's demand. Keep actual selling manual.
6. In Trade, identify a weak slot from the current pins, explain the step up and generate a league-specific Instant Buyout search. Offer comparable listings separately. Accept explicitly copied offers and compare against the equipped pin and budget locally. Treat all prices as asking prices.

## Visual system

Use charcoal panels, warm parchment text, gold filigree and muted teal for context. Gold marks the next action. Use numbered medallions, serif headings and existing skill references. Keep secondary labels in a legible sans serif, and use words alongside colours. Only the vendor strip takes clicks on top of a game menu. Hide it promptly. Keep the tool visibly independent of GGG.

## Verification

Run the low-priority off-screen harness with simulated menu text, passive nodes, offers, and virtual key transitions. Decode generated trade links locally. Check negative cases, stale data and budget limits. Check the packaged executable in isolation. Real game bindings, detection at the player's resolution, the vendor field and trade website acceptance need live validation.
