using System;
using System.IO;
using Caravans.FrontDoor;
using NUnit.Framework;
using UnityEngine;

namespace Caravans.Play.Tests
{
    public class AchievementTests
    {
        string previousOverride;
        Func<string, bool> previousValidator;
        string folder;

        [SetUp]
        public void SetUp()
        {
            previousOverride = SaveSlot.DirectoryOverride;
            previousValidator = SaveSlot.Validator;
            folder = Path.Combine(Application.temporaryCachePath, "caravans-achievement-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            SaveSlot.DirectoryOverride = folder;
            SaveSlot.Validator = RunSaveStore.Validate;
        }

        [TearDown]
        public void TearDown()
        {
            SaveSlot.DirectoryOverride = previousOverride;
            SaveSlot.Validator = previousValidator;
            if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
            {
                try
                {
                    Directory.Delete(folder, true);
                }
                catch (IOException)
                {
                }
            }
        }


        [Test]
        public void TheFirstPieceStillUnlocksOnceAndEmbarkStaysLocked()
        {
            var session = new CaravanSession();
            session.SetCoin(40000);
            Assert.IsFalse(session.AchievementUnlocked("ACH_FIRST_HEIRLOOM"));
            Assert.IsFalse(session.AchievementUnlocked("ACH_SARNS_REST"));
            Assert.IsTrue(session.TryBuyMapPiece(1));
            Assert.AreEqual(1, session.AchievementUnlocks("ACH_FIRST_HEIRLOOM"));
            session.ShotDockAt(PlaceId.Zamath);
            Assert.IsTrue(session.TryBuyMapPiece(2));
            Assert.AreEqual(1, session.AchievementUnlocks("ACH_FIRST_HEIRLOOM"));
            Assert.IsFalse(session.AchievementUnlocked("ACH_SARNS_REST"));
        }

        [Test]
        public void UnlockWithoutSteamStillSetsTheLocalFlag()
        {
            var session = new CaravanSession();
            session.SetCoin(40000);
            Assert.DoesNotThrow(() => session.TryBuyMapPiece(1));
            Assert.IsTrue(session.AchievementUnlocked("ACH_FIRST_HEIRLOOM"));
            Assert.AreEqual(1, session.AchievementUnlocks("ACH_FIRST_HEIRLOOM"));
        }

        [Test]
        public void ContinueKeepsUnlocksAndAFreshRunClearsThem()
        {
            var session = new CaravanSession();
            session.ShotDockAt(PlaceId.Kharun);
            session.SetCoin(40000);
            Assert.IsTrue(session.TryBuyMapPiece(1));
            Assert.AreEqual(0, session.AchievementUnlocks("ACH_RANK_5"));
            Assert.AreEqual(1, session.AchievementUnlocks("ACH_FIRST_HEIRLOOM"));

            Assert.IsTrue(RunSaveStore.TryWrite(session));
            CaravanSession loaded;
            Assert.IsTrue(RunSaveStore.TryLoad(out loaded));
            Assert.IsFalse(loaded.AchievementUnlocked("ACH_RANK_5"));
            Assert.IsTrue(loaded.AchievementUnlocked("ACH_FIRST_HEIRLOOM"));
            Assert.AreEqual(0, loaded.AchievementUnlocks("ACH_RANK_5"));
            Assert.AreEqual(1, loaded.AchievementUnlocks("ACH_FIRST_HEIRLOOM"));

            var fresh = new CaravanSession();
            Assert.IsFalse(fresh.AchievementUnlocked("ACH_FIRST_HEIRLOOM"));
            Assert.IsFalse(fresh.AchievementUnlocked("ACH_SARNS_REST"));
            Assert.IsFalse(fresh.AchievementUnlocked("ACH_RANK_5"));
        }


        [Test]
        public void ASoftResetKeepsTheFlagsAndDoesNotRefireThem()
        {
            var session = new CaravanSession();
            session.SetCoin(40000);
            Assert.IsTrue(session.TryBuyMapPiece(1));
            Assert.AreEqual(1, session.AchievementUnlocks("ACH_FIRST_HEIRLOOM"));
            Assert.IsTrue(session.DepartTo(PlaceId.Draven));
            session.SetKit(0.05f, 0.05f);
            session.SpendRoadHours(1f);
            Assert.IsFalse(session.DeathPending);
            session.ShotOpenDeath();
            Assert.IsTrue(session.DeathPending);
            session.ContinueDeath();
            Assert.IsFalse(session.DeathPending);
            Assert.IsTrue(session.AchievementUnlocked("ACH_FIRST_HEIRLOOM"));
            Assert.AreEqual(1, session.AchievementUnlocks("ACH_FIRST_HEIRLOOM"));
            Assert.IsFalse(session.AchievementUnlocked("ACH_RANK_5"));
            Assert.AreEqual(0, session.AchievementUnlocks("ACH_RANK_5"));
        }
    }
}
