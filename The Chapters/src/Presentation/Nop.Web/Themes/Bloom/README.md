# FoxNetSoft Bloom - theme for nopCommerce 5.00

A free beauty and cosmetics theme by FoxNetSoft for skincare, make-up, perfume and wellness stores:
blush, cream and white with a soft-gold accent, a light serif for headings, arches, soft window light and
product photos on tinted tiles. It works on its own; the optional companion plugin **FoxNetSoft.ThemeBloom**
("Bloom Theme Settings") adds colour presets, layout and font options, the home page blocks (hero picture,
promise row, routine in 3 steps, bundle promo, promo tiles, brands strip), the footer text and custom CSS.

## Install

1. Admin > Configuration > Local plugins > **Upload plugin or theme**, choose `foxnetsoft.themebloom.zip`.
   It contains the theme (`Themes\Bloom`) and the plugin (`Plugins\FoxNetSoft.ThemeBloom`).
   Without the upload: copy the folder `Bloom` to `<site>\Themes\` (and the plugin folder to `<site>\Plugins\`).
2. Admin > Configuration > Settings > General settings > **Store theme**: choose *FoxNetSoft Bloom*
   (per store in a multi-store installation). Restart the application once after copying the files.
3. Optional: install *Bloom Theme Settings* in Local plugins and set the theme up on its configure page
   (FoxNetSoft > Bloom theme > Settings). No serial number is needed: the theme and the plugin are free.
4. Click through the home page, a category, a product (simple and grouped), a brand page, the cart and the checkout once.

The theme has `"SupportRTL": true`: one stylesheet serves left-to-right and right-to-left languages.

## Beauty features (native nopCommerce data, no extra plugin)

| Feature | How to use it |
|---|---|
| Ingredients, benefits, how to use | Create specification attribute **groups** (Catalog > Attributes > Specification attributes > Groups), e.g. "Key ingredients", "Benefits", "How to use", and assign the attributes to them. Each group is an accordion panel on the product page, after the description. Attributes without a group form the last panel, "Specifications". |
| Benefit chips | The groups named in the resource `Themes.Bloom.Specs.ChipGroups` (default `Benefits`; several names separated by `;`) are also shown as icon chips under the short description. Add the benefits as options of one attribute (e.g. "Benefit": Hydrating, Brightening, Vegan). The icon follows the text: hydrat/moistur -> drop, bright/glow/spf -> sun, night/repair -> moon, sooth/calm/sensitive/fragrance-free -> feather, vegan/natural/plant/organic -> leaf, cruelty -> bunny, dermatolog/clinic/acid/retinol -> flask, recycl/refill -> recycle, long/lasting -> clock, scent/floral/rose -> flower, protect/barrier -> shield, anything else -> sparkle. Map more in custom CSS: `.bloom-chip[data-bloom-chip*="peptide"] { --bloom-i: var(--bloom-i-flask); }` |
| Step lists | Groups named in `Themes.Bloom.Specs.StepGroups` (default `How to use`) are numbered steps (attribute name = step title, value = text). |
| Brand stories | A manufacturer page opens with the manufacturer's picture in an arch, its name and its description (the story), full width above the filters and products. The brands strip on the home page comes from the companion plugin. |
| Sets and bundles | A **grouped product** is shown as a set: "In this set" with numbered lines. "Customers who bought this item also bought" and the cart cross-sells are shown as a bundle strip joined by + marks. Required products show nop's own cart message. |
| Shades | Colour squares and image squares attributes are round swatches; other radio attributes (sizes) are pills. |

## What the theme changes

Views overridden (each started as a copy of the nopCommerce 5.00 default view; every widget zone,
id, class and script hook of the default view is kept):

| View | Change |
|---|---|
| `Views/_ViewImports.cshtml` | copy of `Views/_ViewImports.cshtml` of nopCommerce |
| `Views/Shared/Head.cshtml` | one stylesheet (`styles.css`) for LTR and RTL; Swiper and jQuery UI CSS as the default theme |
| `Views/Shared/_Root.cshtml` | header wrapper (sticky), navigation row = mobile drawer, back-to-top button, `bloom.js` |
| `Views/Shared/_Header.cshtml` | blush announcement bar; search - centred logo - account / wishlist / cart |
| `Views/Shared/Components/HeaderLinks/Default.cshtml` | line icons with gold counters, account menu |
| `Views/Shared/Components/Footer/Default.cshtml` | newsletter card, store column, footer menus, payment marks, credit line |
| `Views/Shared/_ProductBox.cshtml` | portrait card with badges (saving in %, "New"); the wishlist heart sits on the picture |
| `Views/Home/Index.cshtml` | intro with arch, new zones (see below), "Shop by category" heading |
| `Views/Product/ProductTemplate.Simple.cshtml` | brand eyebrow, price under the name, benefit chips, buy column, facts, accordion |
| `Views/Product/ProductTemplate.Grouped.cshtml` | the same for a set, "In this set" over the associated products |
| `Views/Product/_ProductSpecifications.cshtml` | one accordion panel per specification attribute group (chips, steps or list) |
| `Views/Product/_BloomBenefitChips.cshtml` | new partial: benefit chips under the short description |
| `Views/Product/_Availability.cshtml` | class `stock--out` on an out-of-stock product |
| `Views/Catalog/ManufacturerTemplate.ProductsInGridOrLines.cshtml` | brand story hero (picture, name, description) above the columns |

Everything else (category, search, cart, checkout, account, blog, topics, ...) is styled by CSS only.

## Widget zones added by Bloom

| Zone | Where |
|---|---|
| `bloom_header_topbar` | announcement bar, centred (a short note, e.g. "Two free samples with every order") |
| `bloom_home_hero` | home page, after `home_page_top` (sliders: FoxNetSoft SliderManager, nop's Swiper widget); with a slider the intro shows the text only |
| `bloom_home_intro_media` | the arch beside the HomepageText topic (companion plugin: hero picture) |
| `bloom_home_usp` | promise row under the intro (companion plugin) |
| `bloom_home_routine` | "Your routine in 3 steps", after the categories (companion plugin) |
| `bloom_home_bundle` | bundle promo, after featured products (companion plugin) |
| `bloom_home_promo` | promo tiles, after the bundle promo (companion plugin) |
| `bloom_home_brands` | brands strip, after best sellers (companion plugin) |
| `bloom_home_finder` | reserved for a skin quiz / routine finder plugin (styled `.bloom-finder`) |
| `bloom_footer_about` | footer, under the store name (companion plugin) |

The home intro shows the topic **HomepageText** (Admin > Content management > Topics): its title is the large
heading, its body the text (a link with class `button-1` becomes a button).

## Customising

Everything reads CSS custom properties defined in `:root` at the top of `Content/css/styles.css`.
Override them in the plugin's *Custom CSS* field, or in a small stylesheet of your own:

```css
:root {
  --bloom-primary: #9a4a5c;        /* buttons, links, active states */
  --bloom-primary-hover: #7f3a4b;
  --bloom-on-primary: #ffffff;
  --bloom-accent: #c6a26b;         /* soft gold: stars, counters, ornaments */
  --bloom-on-accent: #2c2124;
  --bloom-gold-text: #8a6a36;      /* gold text on white */
  --bloom-tint / --bloom-tint-2    /* blush picture tiles and panels */
  --bloom-bg / --bloom-surface / --bloom-surface-2 (cream) / --bloom-border
  --bloom-text / --bloom-text-muted / --bloom-link
  --bloom-footer-bg / --bloom-footer-text / --bloom-footer-muted
  --bloom-radius-sm / -md / -lg, --bloom-arch, --bloom-shadow-1 / -2
  --bloom-font / --bloom-font-heading, --bloom-heading-weight, --bloom-fs-base ... --bloom-fs-3xl
  --bloom-container: 1320px;       /* page width */
  --bloom-grid-min: 250px;         /* minimum product card width */
}
```

Classes on `<html>` (set by the plugin, or by hand in a custom layout):
`bloom-preset-blush|sage|lavender|cashmere|noir`, `bloom-sticky-header`, `bloom-container-1200|1560|full`,
`bloom-corners-rounded|square`, `bloom-font-didone|humanist|sans`, `bloom-grid-3|5`, `bloom-hide-payments`.
`html[data-bloom-preset="sage"]` works too.

Images: replace `Content/images/logo.png` (or upload a logo in General settings), the payment marks in
`Content/images/payments/*.svg` (neutral text marks - use the official marks your payment provider allows),
the icons in `Content/images/icons/*.svg` (24 x 24 fine-line icons, used as CSS masks) and the line drawing
`Content/images/still-life.svg` (shown in the intro arch and on brand pages without a picture).

## Files

```
theme.json, preview.jpg
Content/css/styles.css   all styles (tokens, presets, components, pages, beauty features, plugin skins, RTL)
Content/css/print.css    printed order details
Content/js/bloom.js      sticky header, drawer, mega menu, counters, back to top, mobile buy bar, sticky gallery
Content/images/          logo, still life, icons, payment marks, loading ring
Views/                   the overrides listed above
```

## Notes

- No web fonts are downloaded: installed font stacks only (light serif headings: Cormorant Garamond, Didot,
  Bodoni 72, Sitka, Baskerville, Palatino, Georgia...; text: Avenir Next, Segoe UI, system fonts).
- Benefit chips cannot be shown on product cards: nopCommerce prepares specification attributes for catalogue
  cards only on the compare page.
- The plugin writes a small inline `<style>` (custom colours, custom CSS) into the head. A store with a strict
  Content-Security-Policy must allow it (nonce or `style-src 'unsafe-inline'`). The presets need no inline code.
- "Powered by nopCommerce" stays in the footer as the nopCommerce licence requires, unless the store has a
  copyright removal key.
- "Designed by FoxNetSoft" (a `nofollow` link) can be removed with *Hide theme developer* on the plugin's
  configure page, card Footer.
