# Level 98 finite egg supply

The retained opening has 51 visible eggs and a 101-egg goal. Eggs also enter during refill. The data therefore reserves 50 additional eggs; creating one debits the reserve without changing the collection goal. Removing an egg advances the goal once.

The exact source insertion weights and ordering remain unknown. The local implementation uses a deterministic one-in-three candidate rate while reserve remains and forces an egg when none are visible. This policy is an implementation choice. It is not a claim about Match Villains' private generator.

| Settled frame | Egg goal remaining | Visible eggs | Remaining unseen supply |
| --- | ---: | ---: | ---: |
| Opening | 101 | 51 | 50 |
| After move 1, before move 2 | 89 | 39 | 50 |
| After move 2, before move 3 | 83 | 40 | 43 |
| After move 4 | 73 | 37 | 36 |
| After move 11 | 10 | 6 | 4 |
| After move 12 | 0 | 0 | 0 |

Between the first two settled results, the goal falls by six while the number of visible eggs rises from 39 to 40. This requires seven new eggs to have entered. The opening's extra fifty cannot be represented by static obstacle placement alone.

All frames come from `Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_7b950223-4c19-4202-a71d-46e974aa7faf/Screens/`. [Visual investigation sheet](L98EggInvestigationAtlas.png) shows the opening, successive upper-field changes, and later depletion. Cell counts and source hashes are in [Level98EggSupply.json](Level98EggSupply.json).

The native Unity verification entry is `HeartOfTheRain.Verification.ChapterTwoReferenceEggReserveVerification.Run`. It checks quota conservation through actual top-entry births, six seeded accepted-command streams, rejected commands, serialized checkpoint recovery, tampered reserve rejection, and terminal replay. Test results belong to the associated Unity run; the screenshot census itself is static evidence analysis.

The native Unity 2022.3.62f3 run passed 953 checks with 42 actual top-entry egg births, 48 collections, and 123 checkpoint round trips. [Native result](../Chapter2Draft/ReferenceParity/EggReserve.json)
