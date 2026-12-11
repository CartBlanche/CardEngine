# Store and Themes Design

Status: DRAFT for review. Written 2026-12-10. Nothing in sections 4 to 7 is implemented yet; section 3 records what is.

This replaces the file layout and the platform assumptions in [CARDBACK_STORE_ARCHITECTURE.md](CARDBACK_STORE_ARCHITECTURE.md), which stays in the repo for its schemas, pricing and catalog ideas. Where the two disagree, this document wins.

## 1. Goals

1. Let players change how Blackjack looks (table, deck, card back) without code changes per look.
2. Let players buy extra looks, and remove ads, through each platform's own store, behind one API.
3. Keep every game that uses this framework (Blackjack, Blank, Warlords) building and behaving as before.

## 2. Decisions so far

| # | Decision | Date |
|---|----------|------|
| D1 | Themes are three independent choices: table theme, deck theme, card back. | 2026-12-10 |
| D2 | Card backs stay "Red" and "Blue" for now; the store plugs in later. | 2026-12-10 |
| D3 | A `PurchaseService` lives in `MonoGame.Xna.Framework.Net` under `GamerServices`, with one provider per back-end package (Steam, Android, iOS, EOS). Games call only `PurchaseService`. | 2026-12-10 |
| D4 | Products are card backs, table themes, deck themes and remove-ads. | 2026-12-10 |
| D5 | Where there is no store (itch.io, direct builds) the store UI is hidden. Revisit if itch.io per-item purchases turn out to be possible. | 2026-12-10 |
| D6 | Team logos are out. Country flags stay in this document unchanged; the list is cut down closer to the Blackjack release (see section 8). | 2026-12-10 |
| D7 | The Billing library for Android goes in the existing Android package. There is one API in one place; this only concerns NuGet packaging. | 2026-12-10 |
| Open | Whether paid card-back art ships inside the app or is downloaded after purchase (section 6). | |
| Open | The Steam approach: Steam Inventory Service is the working assumption, not confirmed (section 5). | |

## 3. What exists today

Verified against the code on 2026-12-10.

1. **Theme is a string.** `GameSettings.Theme` is "Red" or "Blue". It picks the card back (`"CardBack_" + Theme`) and the shuffle animation (`"shuffle_" + Theme`). `CardsGame` and `GameTable` take it as `string theme`; Warlords passes it too.
2. **Card faces are 56 pre-rendered PNGs** in Blackjack. Royal Flush Rush instead composes a face from 19 glyph textures (front, back, four suits, thirteen ranks) from `Images/Cards/{Theme}/`, falling back per glyph to `Images/Cards/Default/`.
3. **Layout is data** (`UIConstants` screen ratios). **Colors are not**: about 58 `Color.*` uses in the Blackjack core (before step 2).
4. **Steps 1 to 3 are done:** `UiPalette`, `UiTheme`, `UiThemeCatalog` in `1-Framework/Themes`, plus `TableThemeId`, `DeckThemeId` and a `CardBackId` alias in Blackjack's `GameSettings`. The built-in Classic theme matches the original look. Covered by 6 tests.
5. **Warlords** references `1-Framework` and `2-Core` by relative path. It has its own card look (`CardLook`, `FactionPalette`), its own `UIConstants` and settings, and loads one of three table textures itself. None of that is to be replaced.
6. **No purchase code exists** in this repo or in `MonoGame.Xna.Framework.Net`. The Steam package has runtime, sign-in, achievements, leaderboards and P2P only. The `_steamInventory.GetItemCount(...)` lines in the old store document are a sketch, not an API.
7. **Steam App ID is 480** (the Spacewar test app) in `steam_appid.txt`. Purchases cannot be tested against it.

## 4. Theme system

### 4.1 Three choices

- **Table theme** (`TableTheme`): cloth and ring textures, UI palette, font set, button and seat style. Chrome only.
- **Deck theme** (`DeckTheme`): card faces and chips. Blackjack only (see 4.3).
- **Card back**: "Red" or "Blue" today; later a store product id. Stays a separate setting because the store owns it.

### 4.2 Types

Shared, in `1-Framework/Themes` (done in step 1): `UiPalette`, `UiTheme`, `UiThemeCatalog`. A null asset name means "use the game's own asset", which is how Classic keeps every game unchanged.

Blackjack only, to come:

```csharp
public sealed class DeckTheme
{
    public string Id;            // "Classic", "Bold"
    public string GlyphFolder;   // Images/Cards/{Id}, per-glyph fallback to Default
    public FaceLayout Layout;    // rank and suit rectangles as fractions of the card
    public string ChipSet;       // Images/Chips/{Id}
}
// Royal Flush Rush values: rank (0.19, 0.05, 0.34, 0.34); suit centred at y = 0.65, 0.58 wide.
```

### 4.3 Layering and compatibility

1. Only game-agnostic pieces go in `1-Framework` and `2-Core`. Suits, ranks and chips belong to Blackjack. Warlords has none of them.
2. Additive only. `CardsGame` and `GameTable` keep their `string theme` constructor and property. No public member is renamed or removed in `1-Framework` or `2-Core` without agreement first.
3. Each game keeps its own settings class and registers its own themes. Warlords may register a dark-fantasy theme later; its faction palettes stay as they are.
4. After each step: build Blackjack, Blank and Warlords, run the framework tests and `Warlords.Tests`.

### 4.4 Rendering rules (from the project's MonoGame rules)

1. Themes are immutable and loaded once. Reading `UiThemeCatalog.Current.Palette` each frame allocates nothing.
2. Changing theme reloads content on the main thread, at a screen boundary.
3. Card faces are either 3 sprites per card, or baked into one render target per card at theme load (about 6 MB for 52 faces). Decide by measurement.
4. A theme may choose only a Latin font set. CJK text keeps the existing CJK sprite fonts.

### 4.5 Order of work

1. Types, Classic default, settings fields. **Done.**
2. Replace hard-coded colors with palette reads. Only text and chrome colors; never `Color.White` used as a "no tint" argument to `SpriteBatch.Draw`. **Done for the colors that map cleanly** (palette slots Accent, Good, Muted, Highlight, Active; 10 call sites). Left on purpose: the Hit/Stand/Double/Split button colors and the NPC/human/host name colors (these become a button style and a seat style), the achievements and toast colors, and the lobby and browser background clear color (this becomes part of the table theme).
3. Glyph-composed faces with the big-suit layout. **Done, behind a setting.** `CardFaceLayout`, `CardGlyphSet` and `CardFaceBaker` are in `1-Framework/Cards`; Blackjack has a `DeckTheme` with two entries, Classic (the original PNG faces, still the default) and Bold (composed). Faces are baked once at game start into plain textures the same size as the card back, so deal, flip and shuffle animations are untouched. The 18 white glyph textures are in `MonoGame-Samples/Blackjack/Content/Images/Cards/Default/` and are generated by `Tools/CardGlyphs/make_glyphs.py`. To try it, set `"DeckThemeId": "Bold"` in `blackjack_settings.json`. There is no picker in Settings yet (step 4).
   - Risks still to check on a device: baked textures may be lost when Android recreates its GL context (the fix is to bake again when the device resets); the bake loads 52 small render-target passes at game start.
   - Jokers keep their own PNGs. Card backs are unchanged.
4. Velvet Noir, Clean Light and Clean Dark themes, and a theme picker in Settings with a live preview.

Mock-ups for these three themes, at 6 seats on desktop and 3 on mobile, plus the lobby and session browser, are in the "Blackjack UI Redesign" canvas.

## 5. Purchases

### 5.1 API

In `Microsoft.Xna.Framework.GamerServices`, following `AchievementService`, `IAchievementProvider` and `AchievementCatalog`:

```csharp
public enum StorePlatform { Apple, Google, Steam, Epic }

public sealed record ProductDefinition(string Id, IReadOnlyDictionary<StorePlatform, string> StoreIds);

public sealed record StoreProduct(string Id, string Title, string FormattedPrice, string CurrencyCode, bool Owned);

public enum PurchaseStatus { Purchased, AlreadyOwned, Cancelled, Pending, Failed }

public interface IPurchaseProvider
{
    Task<IReadOnlyList<StoreProduct>> GetProductsAsync(IEnumerable<string> ids, CancellationToken ct = default);
    Task<PurchaseStatus> PurchaseAsync(SignedInGamer gamer, string id, CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetOwnedAsync(SignedInGamer gamer, CancellationToken ct = default); // also serves "Restore purchases"
    event EventHandler OwnershipChanged; // late approval, refund, purchase on another device
}
```

`PurchaseService` has a `LiveProvider`, a persistent `LocalProvider` fallback and a `ProductCatalog`. Each platform package's `...PlatformBootstrap.Configure(...)` registers its provider, as it does for achievements.

Rules:

1. One logical product id (for example `cardback.flag.au`, `theme.table.velvetnoir`, `removeads`) maps to each store's own id through the catalog.
2. The game shows `FormattedPrice` from the store. It never hard-codes a price.
3. All products are non-consumable.
4. Where no live provider is registered, the store UI is hidden (D5).

### 5.2 Per platform

| Platform | Mechanism | Notes |
|---|---|---|
| iOS | StoreKit | A "Restore purchases" button is required. Listen for late transactions. StoreKit 2 is Swift-only to our knowledge, so either a small Swift wrapper or the .NET StoreKit 1 bindings. To be checked before choosing. |
| Android | Google Play Billing (`Xamarin.Android.Google.BillingClient`) | Acknowledge each purchase within 3 days or Google refunds it. Query owned items at start-up. |
| Steam | Steam Inventory Service (working assumption) | Steam holds ownership and uses the overlay for checkout, with no backend of ours. Needs a real App ID, item definitions and prices in Steamworks, and new `SteamInventory` calls (owned items, prices, `StartPurchase`). One DLC per item is the alternative, rejected for the number of items. To be confirmed against the Steamworks documentation. |
| Epic (EOS) | EOS Ecom (offers and entitlements) | Only if we ship on Epic. The EOS back-end has not run against a real account yet. |
| itch.io, direct | None | Store UI hidden (D5). |

### 5.3 Testing needs real accounts

TestFlight sandbox, Play internal testing tracks, and a Steam app with items. The README of `MonoGame.Xna.Framework.Net` says the Android and iOS back-ends are not verified even for networking, so purchases add another unverified layer.

## 6. Open question: where the paid art lives

Whether paid card-back art ships in the app or is downloaded after a verified purchase.

- **Bundled:** simple, works offline, other players' backs render in multiplayer. A modified client can unlock everything by editing the local inventory or extracting the images.
- **Downloaded after a verified purchase:** stops the casual cheat. Needs a server and a CDN, and other players' backs are fetched by id on demand.
- A determined cheater can fake ownership on the client either way, and emulators exist for Steam.

Proposal: do not decide yet. Read card-back art through a small asset-source interface that can be bundled today and served from a CDN later. Ship the first release bundled, with a signed local inventory. Seeing another player's back never needs ownership; only selecting one does.

Custom photo backs stay local only.

## 7. Other open items

1. Whether the Android Billing dependency stays in the existing Android package (current decision, D7).
2. Whether itch.io offers per-item purchases (D5 says hidden until then).
3. Product price points per platform; the old document assumed $0.99 for every card back.
4. Whether table and deck themes are paid, free or mixed.
5. Ad support, per `ADS_IMPLEMENTATION_GUIDE.md`, uses the same `removeads` product.

## 8. Flags: review before release

The original list of 195 flags is kept in full in Appendix A. None has been removed. Team logos are out (D6). Before a Blackjack release, review the list below. This is a starting point for a proper review, not legal advice.

1. **Religious text on the flag:** Saudi Arabia, Afghanistan (the current flag), Iraq, Iran, Brunei. On a card back in a gambling-themed game these are likely to offend.
2. **Disputed status:** Taiwan, Kosovo, Palestine. Apple and Google restrict Taiwan's flag in the China storefronts. Calling any of them a "country" is the sensitive part, so label them "flags".
3. **State arms on the flag:** Mexico and Spain have laws on commercial use of their flags and arms. Check others that carry arms, for example Portugal and the Dominican Republic.
4. **Current events:** Russia and Ukraine.
5. **Count:** the old document says "195 (all UN-recognized nations + 3 territories)" but lists Taiwan, Kosovo and Palestine; the number and wording need correcting.

## Appendix A: original flag list (unchanged)

Copied from `CARDBACK_STORE_ARCHITECTURE.md`, section "Category 1: Country Flags". Kept whole on purpose. Cut it down near the release, not now.

### Category 1: Country Flags (195 items)

**Total Flags:** 195 (all UN-recognized nations + 3 territories)

**Organized by Region:**

#### North America (23 flags)
- 🇺🇸 United States
- 🇨🇦 Canada
- 🇲🇽 Mexico
- 🇧🇿 Belize
- 🇨🇷 Costa Rica
- 🇸🇻 El Salvador
- 🇬🇹 Guatemala
- 🇭🇳 Honduras
- 🇳🇮 Nicaragua
- 🇵🇦 Panama
- 🇦🇬 Antigua and Barbuda
- 🇧🇸 Bahamas
- 🇧🇧 Barbados
- 🇩🇲 Dominica
- 🇩🇴 Dominican Republic
- 🇬🇩 Grenada
- 🇭🇹 Haiti
- 🇯🇲 Jamaica
- 🇰🇳 Saint Kitts and Nevis
- 🇱🇨 Saint Lucia
- 🇻🇨 Saint Vincent and the Grenadines
- 🇹🇹 Trinidad and Tobago
- 🇨🇺 Cuba

#### South America (12 flags)
- 🇦🇷 Argentina
- 🇧🇴 Bolivia
- 🇧🇷 Brazil
- 🇨🇱 Chile
- 🇨🇴 Colombia
- 🇪🇨 Ecuador
- 🇬🇾 Guyana
- 🇵🇪 Peru
- 🇵🇾 Paraguay
- 🇸🇷 Suriname
- 🇺🇾 Uruguay
- 🇻🇪 Venezuela

#### Europe (44 flags)
- 🇦🇱 Albania
- 🇦🇩 Andorra
- 🇦🇹 Austria
- 🇧🇾 Belarus
- 🇧🇪 Belgium
- 🇧🇦 Bosnia and Herzegovina
- 🇧🇬 Bulgaria
- 🇭🇷 Croatia
- 🇨🇾 Cyprus
- 🇨🇿 Czech Republic
- 🇩🇰 Denmark
- 🇪🇪 Estonia
- 🇫🇮 Finland
- 🇫🇷 France
- 🇩🇪 Germany
- 🇬🇷 Greece
- 🇭🇺 Hungary
- 🇮🇸 Iceland
- 🇮🇪 Ireland
- 🇮🇹 Italy
- 🇽🇰 Kosovo
- 🇱🇻 Latvia
- 🇱🇮 Liechtenstein
- 🇱🇹 Lithuania
- 🇱🇺 Luxembourg
- 🇲🇰 North Macedonia
- 🇲🇹 Malta
- 🇲🇩 Moldova
- 🇲🇨 Monaco
- 🇲🇪 Montenegro
- 🇳🇱 Netherlands
- 🇳🇴 Norway
- 🇵🇱 Poland
- 🇵🇹 Portugal
- 🇷🇴 Romania
- 🇷🇺 Russia
- 🇸🇲 San Marino
- 🇷🇸 Serbia
- 🇸🇰 Slovakia
- 🇸🇮 Slovenia
- 🇪🇸 Spain
- 🇸🇪 Sweden
- 🇨🇭 Switzerland
- 🇺🇦 Ukraine
- 🇬🇧 United Kingdom

#### Asia (48 flags)
- 🇦🇫 Afghanistan
- 🇦🇿 Azerbaijan
- 🇧🇭 Bahrain
- 🇧🇩 Bangladesh
- 🇧🇹 Bhutan
- 🇧🇳 Brunei
- 🇰🇭 Cambodia
- 🇨🇳 China
- 🇮🇳 India
- 🇮🇩 Indonesia
- 🇮🇷 Iran
- 🇮🇶 Iraq
- 🇮🇱 Israel
- 🇯🇵 Japan
- 🇯🇴 Jordan
- 🇰🇿 Kazakhstan
- 🇰🇵 North Korea
- 🇰🇷 South Korea
- 🇰🇼 Kuwait
- 🇰🇬 Kyrgyzstan
- 🇱🇦 Laos
- 🇱🇧 Lebanon
- 🇲🇾 Malaysia
- 🇲🇻 Maldives
- 🇲🇳 Mongolia
- 🇲🇲 Myanmar
- 🇳🇵 Nepal
- 🇴🇲 Oman
- 🇵🇰 Pakistan
- 🇵🇸 Palestine
- 🇵🇭 Philippines
- 🇶🇦 Qatar
- 🇸🇦 Saudi Arabia
- 🇸🇬 Singapore
- 🇱🇰 Sri Lanka
- 🇸🇾 Syria
- 🇹🇼 Taiwan
- 🇹🇯 Tajikistan
- 🇹🇭 Thailand
- 🇹🇱 East Timor
- 🇹🇷 Turkey
- 🇹🇲 Turkmenistan
- 🇦🇪 United Arab Emirates
- 🇺🇿 Uzbekistan
- 🇻🇳 Vietnam
- 🇾🇪 Yemen
- 🇬🇪 Georgia
- 🇦🇲 Armenia

#### Africa (54 flags)
All 54 African nation flags in standard order (Algeria, Angola, Benin, Botswana, Burkina Faso, Burundi, Cameroon, Cape Verde, Central African Republic, Chad, Comoros, Congo, Democratic Republic of the Congo, Djibouti, Egypt, Equatorial Guinea, Eritrea, Eswatini, Ethiopia, Gabon, Gambia, Ghana, Guinea, Guinea-Bissau, Ivory Coast, Kenya, Lesotho, Liberia, Libya, Madagascar, Malawi, Mali, Mauritania, Mauritius, Morocco, Mozambique, Namibia, Niger, Nigeria, Rwanda, Sao Tome and Principe, Senegal, Seychelles, Sierra Leone, Somalia, South Africa, South Sudan, Sudan, Togo, Tunisia, Uganda, Zambia, Zimbabwe)

#### Oceania (14 flags)
- 🇦🇺 Australia
- 🇫🇯 Fiji
- 🇰🇮 Kiribati
- 🇲🇭 Marshall Islands
- 🇫🇲 Micronesia
- 🇳🇷 Nauru
- 🇳🇿 New Zealand
- 🇵🇦 Palau
- 🇵🇬 Papua New Guinea
- 🇼🇸 Samoa
- 🇸🇧 Solomon Islands
- 🇹🇴 Tonga
- 🇹🇻 Tuvalu
- 🇻🇺 Vanuatu

