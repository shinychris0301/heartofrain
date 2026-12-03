using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;

namespace HeartOfTheRain.App.Profile {
    // Append new kinds so serialized receipts retain their original values.
    public enum PrizeWheelKind { Coins, Hammer, Rocket, Life, Axe, Bomb, GoldenSeeker, Ram, RainbowOrb }

    public sealed class PrizeWheelPrize {
        public PrizeWheelKind Kind { get; }
        public int Amount { get; }

        internal PrizeWheelPrize(PrizeWheelKind kind, int amount) {
            Kind = kind;
            Amount = amount;
        }
    }

    public sealed class PrizeWheelOffer {
        internal string PlayerId { get; }
        internal bool LifePrizeAvailable { get; }
        internal int CatalogVersion { get; }
        public long Day { get; }
        public bool IsFree => Cost == 0;
        public int Cost { get; }
        public int Coins { get; }
        public bool CanSpin => Coins >= Cost;
        public IReadOnlyList<PrizeWheelPrize> Prizes { get; }

        internal PrizeWheelOffer(PlayerProfile player, long day, int cost, IReadOnlyList<PrizeWheelPrize> prizes, int catalogVersion) {
            PlayerId = player.playerId;
            LifePrizeAvailable = player.lives < player.maxLives;
            CatalogVersion = catalogVersion;
            Day = day;
            Cost = cost;
            Coins = player.coins;
            Prizes = prizes;
        }
    }

    [Serializable]
    public sealed class PrizeWheelReceipt {
        public string CommandId;
        public long Day;
        public int Cost, PrizeIndex, Amount, CatalogVersion;
        public PrizeWheelKind Kind;
        public bool LifePrizeAvailable;
    }

    public sealed class PrizeWheelOfferChangedException : InvalidOperationException {
        public PrizeWheelOfferChangedException() : base("The Prize Wheel offer changed") { }
    }

    public sealed class PrizeWheelInsufficientCoinsException : InvalidOperationException {
        public PrizeWheelInsufficientCoinsException() : base("Not enough coins") { }
    }

    /// <summary>Atomically settles a spin in the local economy profile.</summary>
    public sealed class PrizeWheelService {
        public const int PaidSpinCoins = 100;
        const int Version = 3;
        const int PreviousVersion = 2;
        const int PreviousPaidSpinCoins = 300;
        const int LegacyVersion = 1;
        const int LegacyPaidSpinCoins = 200;
        const int CoinSlot = 0;
        const int LifeSlot = 3;
        const long LastUtcDay = 2932896;

        static readonly IReadOnlyList<PrizeWheelPrize> LegacyPrizes = Array.AsReadOnly(new[] {
            new PrizeWheelPrize(PrizeWheelKind.Coins, 25),
            new PrizeWheelPrize(PrizeWheelKind.Hammer, 1),
            new PrizeWheelPrize(PrizeWheelKind.Rocket, 1),
            new PrizeWheelPrize(PrizeWheelKind.Life, 1),
            new PrizeWheelPrize(PrizeWheelKind.Coins, 100),
            new PrizeWheelPrize(PrizeWheelKind.Axe, 1),
            new PrizeWheelPrize(PrizeWheelKind.Bomb, 1),
            new PrizeWheelPrize(PrizeWheelKind.GoldenSeeker, 1)
        });
        static readonly IReadOnlyList<PrizeWheelPrize> LegacyFullLivesPrizes = WithCoinPrize(LegacyPrizes, LifeSlot, 25);
        static readonly IReadOnlyList<PrizeWheelPrize> PreviousPrizes = Array.AsReadOnly(new[] {
            new PrizeWheelPrize(PrizeWheelKind.Coins, 100),
            new PrizeWheelPrize(PrizeWheelKind.Hammer, 2),
            new PrizeWheelPrize(PrizeWheelKind.Rocket, 3),
            new PrizeWheelPrize(PrizeWheelKind.Life, 1),
            new PrizeWheelPrize(PrizeWheelKind.Coins, 500),
            new PrizeWheelPrize(PrizeWheelKind.Ram, 2),
            new PrizeWheelPrize(PrizeWheelKind.Bomb, 2),
            new PrizeWheelPrize(PrizeWheelKind.RainbowOrb, 1)
        });
        static readonly IReadOnlyList<PrizeWheelPrize> PreviousFullLivesPrizes = WithCoinPrize(PreviousPrizes, LifeSlot, 150);
        static readonly IReadOnlyList<PrizeWheelPrize> StandardPrizes = WithCoinPrize(PreviousPrizes, CoinSlot, 200);
        static readonly IReadOnlyList<PrizeWheelPrize> FullLivesPrizes = WithCoinPrize(StandardPrizes, LifeSlot, 150);

        static IReadOnlyList<PrizeWheelPrize> WithCoinPrize(IReadOnlyList<PrizeWheelPrize> prizes, int slot, int coins) {
            var updated = prizes.ToArray();
            updated[slot] = new PrizeWheelPrize(PrizeWheelKind.Coins, coins);
            return Array.AsReadOnly(updated);
        }

        readonly ProfileService profile;
        readonly Func<long> utcNow;
        readonly Func<int, int> choose;

        public PrizeWheelService(ProfileService profile, Func<long> utcNow, Func<int, int> choose = null) {
            this.profile = profile ?? throw new ArgumentNullException(nameof(profile));
            this.utcNow = utcNow ?? throw new ArgumentNullException(nameof(utcNow));
            this.choose = choose ?? ChooseUniformly;
        }

        public PrizeWheelOffer View() => View(profile.Read());
        internal PrizeWheelOffer View(PlayerProfile player) => BuildOffer(player, UtcDay(utcNow()));

        public PrizeWheelReceipt Spin(string commandId, PrizeWheelOffer offer) {
            if (!Guid.TryParseExact(commandId, "N", out var id) || id.ToString("N") != commandId)
                throw new ArgumentException("Invalid spin command", nameof(commandId));
            if (offer == null) throw new ArgumentNullException(nameof(offer));

            var prior = FindReceipt(profile.Read(), commandId, offer);
            if (prior != null) return prior;

            long now = utcNow();
            long day = UtcDay(now);
            int? selectedIndex = null;
            return profile.Change(player => {
                var existing = FindReceipt(player, commandId, offer);
                if (existing != null) return existing;

                var current = BuildOffer(player, day);
                // A free spin can never silently turn into a coin spend, and
                // life availability must match the reward artwork the player saw.
                if (offer.Day != day || offer.Cost != current.Cost || offer.CatalogVersion != current.CatalogVersion ||
                    offer.LifePrizeAvailable != current.LifePrizeAvailable)
                    throw new PrizeWheelOfferChangedException();
                if (!current.CanSpin) throw new PrizeWheelInsufficientCoinsException();

                // Fixed across compare-and-swap retries, even under competing profile writes.
                if (!selectedIndex.HasValue) selectedIndex = choose(current.Prizes.Count);
                int slot = selectedIndex.Value;
                if (slot < 0 || slot >= current.Prizes.Count) throw new InvalidOperationException("Invalid prize index");
                var prize = current.Prizes[slot];
                var receipt = new PrizeWheelReceipt {
                    CommandId = commandId,
                    Day = day,
                    Cost = current.Cost,
                    PrizeIndex = slot,
                    Kind = prize.Kind,
                    Amount = prize.Amount,
                    CatalogVersion = current.CatalogVersion,
                    LifePrizeAvailable = current.LifePrizeAvailable
                };
                Apply(player, receipt, now);
                player.prizeWheelSpins.Add(receipt);
                return receipt;
            });
        }

        static long UtcDay(long unixSeconds) {
            if (unixSeconds < 0 || unixSeconds / 86400 > LastUtcDay)
                throw new InvalidOperationException("Invalid UTC time for Prize Wheel");
            return unixSeconds / 86400;
        }

        static PrizeWheelOffer BuildOffer(PlayerProfile player, long day) {
            var latestFreeSpin = player.prizeWheelSpins.LastOrDefault(spin => spin.Cost == 0);
            int cost = latestFreeSpin == null || latestFreeSpin.Day < day ? 0 : PaidSpinCoins;
            // Players at the life cap see and receive coins in the life slot.
            var prizes = player.lives < player.maxLives ? StandardPrizes : FullLivesPrizes;
            return new PrizeWheelOffer(player, day, cost, prizes, Version);
        }

        static PrizeWheelReceipt FindReceipt(PlayerProfile player, string commandId, PrizeWheelOffer offer) {
            if (player.playerId != offer.PlayerId) throw new PrizeWheelOfferChangedException();
            var previous = player.prizeWheelSpins.FirstOrDefault(spin => spin.CommandId == commandId);
            if (previous != null && (previous.Day != offer.Day || previous.Cost != offer.Cost
                || previous.CatalogVersion != offer.CatalogVersion || previous.LifePrizeAvailable != offer.LifePrizeAvailable))
                throw new InvalidOperationException("Spin command reused with a different offer");
            return previous;
        }

        // Rejection sampling gives each of the eight displayed wedges equal odds.
        static int ChooseUniformly(int count) {
            var draw = new byte[1];
            int acceptedRange = 256 - 256 % count;
            using (var random = RandomNumberGenerator.Create()) {
                do { random.GetBytes(draw); } while (draw[0] >= acceptedRange);
            }
            return draw[0] % count;
        }

        static void Apply(PlayerProfile player, PrizeWheelReceipt receipt, long now) {
            var delta = Delta(receipt);
            checked {
                player.coins += (int)delta[0];
                player.lives += (int)delta[2];
                for (int i = 0; i < 4; i++) {
                    player.starting[i] += (int)delta[4 + i];
                    player.tools[i] += (int)delta[8 + i];
                }
            }
            if (receipt.Kind == PrizeWheelKind.Life) {
                if (player.lives >= player.maxLives) player.livesRefillDueUnix = 0;
                else if (player.livesRefillDueUnix == 0) player.livesRefillDueUnix = now + LifeRules.RegenerationSeconds;
            }
        }

        internal static long[] Delta(PrizeWheelReceipt receipt) {
            var delta = new long[12];
            delta[0] = -receipt.Cost;
            switch (receipt.Kind) {
                case PrizeWheelKind.Coins: delta[0] += receipt.Amount; break;
                case PrizeWheelKind.Life: delta[2] = receipt.Amount; break;
                case PrizeWheelKind.Rocket: delta[4] = receipt.Amount; break;
                case PrizeWheelKind.Bomb: delta[5] = receipt.Amount; break;
                case PrizeWheelKind.RainbowOrb: delta[6] = receipt.Amount; break;
                case PrizeWheelKind.GoldenSeeker: delta[7] = receipt.Amount; break;
                case PrizeWheelKind.Hammer: delta[8] = receipt.Amount; break;
                case PrizeWheelKind.Axe: delta[9] = receipt.Amount; break;
                case PrizeWheelKind.Ram: delta[10] = receipt.Amount; break;
                default: throw new InvalidOperationException("Invalid Prize Wheel reward");
            }
            return delta;
        }

        internal static void ValidateJournal(List<PrizeWheelReceipt> receipts) {
            if (receipts.Count == 0) return;
            if (receipts.Count > 100000) throw new InvalidOperationException("Invalid Prize Wheel journal");
            var commands = new HashSet<string>();
            long latestFree = -1;
            foreach (var receipt in receipts) {
                if (receipt == null || !Guid.TryParseExact(receipt.CommandId, "N", out var id)
                    || id.ToString("N") != receipt.CommandId || !commands.Add(receipt.CommandId)
                    || receipt.Day < 0 || receipt.Day > LastUtcDay
                    || (receipt.Cost == 0 ? receipt.Day <= latestFree : receipt.Day > latestFree))
                    throw new InvalidOperationException("Invalid Prize Wheel receipt");
                var (paidCost, catalog) = receipt.CatalogVersion switch {
                    LegacyVersion => (LegacyPaidSpinCoins, receipt.LifePrizeAvailable ? LegacyPrizes : LegacyFullLivesPrizes),
                    PreviousVersion => (PreviousPaidSpinCoins, receipt.LifePrizeAvailable ? PreviousPrizes : PreviousFullLivesPrizes),
                    Version => (PaidSpinCoins, receipt.LifePrizeAvailable ? StandardPrizes : FullLivesPrizes),
                    _ => throw new InvalidOperationException("Invalid Prize Wheel receipt")
                };
                if ((receipt.Cost != 0 && receipt.Cost != paidCost)
                    || receipt.PrizeIndex < 0 || receipt.PrizeIndex >= catalog.Count)
                    throw new InvalidOperationException("Invalid Prize Wheel receipt");
                var prize = catalog[receipt.PrizeIndex];
                if (prize.Kind != receipt.Kind || prize.Amount != receipt.Amount)
                    throw new InvalidOperationException("Invalid Prize Wheel reward");
                if (receipt.Cost == 0) latestFree = receipt.Day;
            }
        }
    }
}
