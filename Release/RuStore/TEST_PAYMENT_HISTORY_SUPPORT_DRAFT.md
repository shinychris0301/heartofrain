# Draft for RuStore developer support — do not send automatically

To: support@rustore.ru

Subject: Pay SDK sandbox payment history fails to load for app 2063777840

Hello RuStore support,

For Console application ID **2063777840** (`com.heartoftherain.game`), **Monetization → Test payments → Payment history** displays **“Failed to load test payments.”** This happens in both Android Chrome and a desktop browser with **SDK: Pay** selected and all search/date/status filters cleared. It is a load error, not an empty-result message.

The tester VK ID is **200006728028**, with Test mode enabled. A 99 ₽ `hotr_coins_1000` sandbox purchase through the official Test Bank succeeded during the 4–5 November 2026 test session. The checkout visibly showed **“Test purchase”**; the game credited 1,000 coins once and retained the balance after restart. The app uses RuStore Pay SDK for Unity 11.1.0. We need to locate this test payment in Console and issue a sandbox refund to verify post-sale status handling.

Could you check why the Pay test-payment history request fails for this application/account and advise how to access or refund the sandbox transaction? Please tell us if you need an invoice or purchase ID; we will provide it only through your secure support channel.

Suggested attachments: a redacted Console error screenshot (`Verification/Evidence/Review167/ConsoleLoadError.png`), the labeled sandbox checkout (`Verification/Evidence/Review166/CheckoutLabel.png`) and Test Bank success (`Verification/Evidence/Review166/TestBankSuccess.png`). No credentials, card details or payment tokens should be attached.

---

Official support route: [RuStore support contact](https://www.rustore.ru/help/contact-support). The [Pay SDK sandbox guide](https://www.rustore.ru/help/developers/monetization/sandbox/testing-sdk-pay) says completed sandbox purchases should appear in Test payments history.
