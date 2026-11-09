# RuStore test-mode support request — draft, not sent

Subject: Pay SDK checkout lacks “Тестовая покупка” for enabled tester

Application ID: `2063777840`  
Android package: `com.heartoftherain.game`  
Tester VK ID: `200006728028`  
Pay SDK: Unity 11.1.0  
RuStore app on physical realme: 1.113.1.0  
Signed test build: versionCode 158, non-debug, same signing identity as the submitted app.

The application has passed first-version moderation. The owner confirms that Test mode is ON for this VK ID in this application's **Monetization → Test payments → Testers** row and that the RuStore app on the phone is signed into that VK ID. The game retrieves product prices and opens the RuStore payment sheet for `hotr_bundle_wellkeeper_c` at 99 ₽, but the sheet offers a normal “Buy for 99 ₽” action and has no “Тестовая покупка” label. We closed it without payment. The issue persists after waiting, restarting the app and upgrading the signed APK. Please verify whether the tester mapping is active for this application and advise how to make the Pay SDK sheet enter test mode.

2 November retest: the game display language was changed to Russian. The phone system locale remained `en-US`, and the RuStore sheet remained in English. After force-stopping and reopening both RuStore and the game, the `hotr_coins_1000` checkout still showed the normal “Buy for 99 ₽” action with neither “Test purchase” nor “Тестовая покупка”. We cancelled before submitting payment. The in-game balance stayed at 2,750 coins; a subsequent status check found no completed purchase and returned to Shop. This is a second product reproducing the missing test-mode marker, not a payment-delivery test.

RuStore's [payment test guide](https://www.rustore.ru/help/developers/monetization/sandbox/testing-sdk-pay) says an unlabelled sheet is a live checkout.

Before sending, attach **redacted** Console and checkout screenshots showing only the application ID, tester VK ID, Test mode switch, and missing test label. Hide account names, card information, purchase identifiers, and payment tokens. Do not send a completed real payment for this diagnosis.
