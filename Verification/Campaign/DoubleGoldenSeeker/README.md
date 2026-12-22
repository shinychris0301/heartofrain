# Golden Seeker pair

Swapping two adjacent Golden Seekers spends one move and consumes both pieces. They merge at the swipe destination, where the normal takeoff pulse runs once. Five Golden Seekers spread out and fly toward separate eligible cells. Each assigned flight hits once. If fewer than five eligible cells remain, the extra seekers launch and fade without hitting a cell. The effect reuses the existing Golden Seeker art and sound.

The model tests exercise a swipe in all four directions, obstacle targeting, independent damage events and checkpoint replay. The scarce-target fixture starts with two eligible landing cells, then checks two hits and three dissolves. The mixed-swap and creation suites also cover existing power interactions and the Rain–Golden–Rain creation sequence. [Model checks](Model/README.md)

The Unity GameplayScreen test uses a disposable level 18 checkpoint with two adjacent Golden Seekers. The real pointer path swaps them, draws five in flight and renders their impacts. Both motion settings settle the same board in one move. [GameplayScreen captures and fixture](GameplayScreen/README.md)

Unity 2022.3.62f3 replayed all 450 published routes through levels 151–300, including their 6,976 moves and per-move checkpoint restores. Two existing Android gesture recordings for levels 249 and 250 were also replayed in the Editor. [Campaign route result](CampaignRoutes.json) · [Reproduction commands](../PlayerPass151_300/Regression/README.md)

The swap registry and effect planner implement the new combination. The existing playback and feedback paths provide its motion and sound, and the seeker's target priority still governs all five flights. The review board has a Golden + Golden preset for reproducing the effect. [Swap registry](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardModel.cs) · [Golden Seeker planner](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/GoldenSeekerComboPlan.cs) · [Live power contacts](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/LivePowerPlan.cs) · [Playback](../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPlayback.cs) · [Feedback](../../../Unity/Assets/HeartOfTheRain/M47/Runtime/FeedbackPlanPure.cs) · [Review preset](../../../Unity/Assets/HeartOfTheRain/M48/Runtime/GameplayReviewTools.cs)

Verification covers the Unity source. Android packaging and validation of the separately pinned server replay worker are pending.
