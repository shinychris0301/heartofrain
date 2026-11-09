# Internal RuStore Pay test — 4 November 2026

## Scope and safety

The owner confirmed that VK tester `200006728028` has Test mode enabled for Console application `2063777840` and authorized internal purchase tests. The connected realme RMX3938RU ran signed, non-development direct-sandbox builds of `com.heartoftherain.game`. Each submitted RuStore scenario visibly displayed **Test purchase / Тестовая покупка**. No payment-card data, purchase token, or receipt identifier was captured in this report. An unlabeled payment sheet was never submitted.

This is a device test of RuStore's sandbox and the app's local durable grant path. It is not a production payment or a server-verified receipt test.

## Physical-device matrix

| RuStore product ID | Shop item | RuStore price | Sandbox outcome observed |
| --- | --- | ---: | --- |
| `hotr_coins_1000` | 1,000 coins | 99 ₽ | Success credited 1,000; a second purchase credited 1,000 again |
| `hotr_coins_5000` | 5,000 coins | 299 ₽ | Android Back cancellation and Unsuccessful scenario gave no coins; later Success credited 5,000 |
| `hotr_coins_10000` | 10,000 coins | 499 ₽ | Success credited 10,000 |
| `hotr_coins_25000` | 25,000 coins | 899 ₽ | Success credited 25,000 |
| `hotr_coins_50000` | 50,000 coins | 1,599 ₽ | Success credited 50,000 |
| `hotr_coins_100000` | 100,000 coins | 2,999 ₽ | Success credited 100,000 |
| `hotr_bundle_wellkeeper_c` | Wellkeeper Kit; 2,000 coins plus items | 99 ₽ | Success credited 2,000; daily cap displayed afterward |
| `hotr_bundle_rainy_day` | Rainy Day Bundle; 3,500 coins plus items | 199 ₽ | Success credited 3,500; daily cap displayed afterward; starting boosters rose by two each |
| `hotr_bundle_rainlight` | Rainlight Reserve; 6,000 coins plus items | 299 ₽ | Success credited 6,000; daily cap displayed afterward |
| `hotr_bundle_village` | Village Treasury; 5,000 coins plus items | 399 ₽ | Success credited 5,000 |
| `hotr_bundle_festival` | Festival Chest; 10,000 coins plus items | 599 ₽ | Success credited 10,000 |
| `hotr_bundle_keepers` | Keeper's Collection; 25,000 coins plus items | 999 ₽ | Success credited 25,000 |

The wallet on the same phone advanced from 3,250 before the matrix to a displayed 246.8K after the last 3,500-coin offer. The intermediate balances followed each expected grant; 1,000 coins remained after a force-stop/relaunch without duplicate credit. The Rainy Day purchase took the displayed balance from 243.3K to 246.8K, and its four starting booster counts rose from 28/28/27/27 to 30/30/29/29. The compact wallet label rounds the exact balance, so the screenshots alone do not prove individual coin digits at the final total.

## Defects found and correction

- During Special carousel movement, the visible Wellkeeper card could open a Rainy Day modal. `ShopPage.Request` used the carousel's rounded motion position to replace the tapped card's offer ID. It now accepts only the tapped button's own offer when that offer matches the selected carousel item, and rejects a stale tap during movement. On Review178 the tapped Rainlight card opened Rainlight details and a transitional Wellkeeper tap did not open an unrelated product. The automatic carousel still warrants longer manual UX review.
- A prior successful purchase could paint “Purchase confirmed” on another product's modal. The direct coordinator now exposes the credited **Shop offer ID**, and the Shop renders success only for that offer. A missing offer ID renders the normal ready state. The native transaction test checks the identity for every catalog offer.
- A cancelled or uncertain SDK callback could display a raw provider code. Pending status now uses localized player-facing copy while retaining the durable recovery action. Review178 Android cancellation showed “A purchase needs checking.”; the subsequent status check offered “Continue shopping” with no coin grant.

## Verification and remaining limits

- Unity Editor direct-transaction suite: 206 checks passed in isolated Review178. It includes all 12 grant contents, exact-once credit, duplicate callback, restart recovery, held payments, cancellation, price/type mismatch, local-day Special caps, journal failures and per-offer status identity.
- Signed Android Review176 and Review178 built with zero errors and three imported Yandex dummy-client warnings each. Review178 was installed over the same package and signing identity; the wallet still displayed 246.8K after force-stop/relaunch, and a repeated Shop entry did not duplicate the Rainy Day grant. APK and build receipts: `Unity/Builds/Review163/`; APK SHA-256: `3816c5357b8f85c1d820e11c9a9970fb513cd0aed551ea0758a52a95a076c875`.
- A physical interruption test submitted the sandbox Successful scenario for a new 1,000-coin order, then force-stopped the game 0.3 seconds later. On restart the wallet still displayed 246.8K. The provider did not return a confirmed matching purchase on the recovery checks; the app kept the outcome uncertain and offered continued shopping without a speculative grant. This test **does not** prove recovery after provider confirmation, because the provider may not have completed the scenario before the process stopped. Its deferred order needs continued reconciliation if RuStore later reports completion.
- A bank-app deep-link return, refund/reversal, a production account, confirmed-provider process death, and cross-device restoration of the device-only wallet remain release gates. A sandbox success does not establish production delivery reliability.

Selected captures are in `Verification/Evidence/Review163`; temporary captures remain under ignored `.verification-cache/PaymentSandbox163`. No payment secrets are included. The test account has been left on Home with no active level.
