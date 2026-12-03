# Journey chapter order

Journey displays chapters in numerical order from 1 through 100. Opening the tab places the current chapter’s row just below the title and focuses its **View Story** button. On a two-column layout, chapters run left to right. Fresh entry uses the player’s saved progress. Closing a story returns to the scroll position from which the player opened it.

The archive uses its existing unlock rule and the measured card height, column count and viewport height to position the list. At the end of the catalog it stops at the bottom of the scroll range. [Chapter order](../../../Unity/Assets/HeartOfTheRain/App/Journey/Runtime/JourneySession.cs) · [Opening position and focus](../../../Unity/Assets/HeartOfTheRain/App/Journey/Runtime/JourneyPage.cs)

## Unity Play Mode

Unity 2022.3.62f3 passed 1,737 gallery checks. The live navigation tab opened Chapter 1 at 29 clears, Chapter 2 at 50 clears and Chapter 3 at 100 clears. The two-column checks placed Chapter 2 beside Chapter 1 and Chapter 3 beside Chapter 4 on the following row. A completed-catalog fixture opened the final card within the scroll bounds. The checks also exercised story reading, returning to a browsed chapter, locked cards and language changes. [Native result](Unity/JourneyGallery.json) · [Chapter 2 entry](Unity/Journey_Chapter2_Entry_720x1600.png) · [Chapter 3 entry](Unity/Journey_Chapter3_Entry_720x1600.png) · [Two-column entry](Unity/Journey_TwoColumns_Chapter3_720x1600.png)

## Signed Android playtest

On the Android 14 QA emulator, the same 100-clear player opened Journey on builds 373 and 374. Build 373 placed Chapter 2 below Chapter 3. In build 374 the page opened on Chapter 3, with Chapter 4 below. Swiping back through the list reached Chapter 2 and then Chapter 1. Each Read button opened the expected illustration, and closing the reader restored the prior scroll position. After leaving for Home while browsing Chapter 1, reopening Journey brought Chapter 3 back into view. [Before](Android/373-Entry.webp) · [After](Android/374-Entry.webp) · [Chapter 2 above Chapter 3](Android/374-Chapter2Panel.webp) · [After returning from Home](Android/374-Reopened.webp)

At 1080 × 1440 the archive opened with Chapters 3 and 4 side by side and Chapters 5 and 6 below them. Tapping Read on the left opened Chapter 3. Navigation preserved the player’s 104 attempts, two chapter chest claims and 8,250 coins. [Two-column screenshot](Android/374-TwoColumnEntry.webp) · [Reader](Android/374-TwoColumnReader.webp) · [Android results](Android-374.json) · [Touch verification script](play_journey.py)

The signed 0.9.185 update installed over build 373 with the same production package and certificate. The package check verified all 100 level definitions, 453 gameplay resources, 41 audio bindings and the 100 Journey chapters against build 373. The Android release build finished with zero errors and warnings. [APK and RuStore notes](../../../Release/RuStore/GOLDEN_HEART_0_9_185_374.md) · [Build receipt](Build.json) · [Package comparison](Comparison.json)

## Upgrade from the published version

On an Android 14 emulator, the previous signed version 0.9.171 (360) opened its campaign-complete notice for a player with 50 clears. Installing build 374 over it preserved both save files byte for byte. On Home the player received 1,000 coins and three of each of the eight boosters. The level 51 preview opened, and a cold restart preserved the 50 attempts, 50 stars, inventory and single chest claim. [Upgrade result](DirectUpgrade/Result.json) · [Previous campaign end](DirectUpgrade/L051-PreviousCampaignEnd.webp) · [Home after the update](DirectUpgrade/L051-UpdatedHome.webp)

Journey opened directly on Chapter 2 for that player. Tapping Read opened the courtyard illustration, and returning to the gallery restored the same position. The player entered level 51 from Home and made a swipe that reduced the move counter from 23 to 22. [Journey capture](DirectUpgrade/Journey-Chapter2.webp) · [Level 51 after the swipe](DirectUpgrade/L051-AfterFirstSwipe.webp) · [Android touch results](DirectUpgrade/JourneyAndPlay.json)

The RuStore upload folder contains seven files. The Russian release notes and five 900 × 1600 JPEGs accompany the signed APK. Four images come from the full campaign playthrough on build 372. The fifth shows this returning player's Journey page on build 374. The release receipt lists each file’s size and SHA-256, the signing checks, the public listing version and the verified privacy, terms and support pages. [Upload files](../../../Release/RuStore/Upload/0.9.185-374) · [Release receipt](Submission.json) · [Full campaign playthrough](../Release372/Levels.md)
