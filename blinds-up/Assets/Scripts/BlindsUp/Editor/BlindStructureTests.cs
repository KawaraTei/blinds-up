using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BlindsUp.Domain;
using BlindsUp.Infrastructure;
using NUnit.Framework;

namespace BlindsUp.Editor {
    public class BlindStructureTests {
        private string directory;
        private TournamentTimerModel model;

        [SetUp]
        public void SetUp() {
            directory = Path.Combine(Path.GetTempPath(), "BlindsUp-" + Guid.NewGuid());
            Directory.CreateDirectory(directory);
            model = Reload();
        }

        [TearDown]
        public void TearDown() {
            Directory.Delete(directory, true);
        }

        private TournamentTimerModel Reload() {
            return new TournamentTimerModel(new JsonBlindStructureRepository(directory));
        }

        [Test]
        public void PresetsHaveTenMinuteRoundsAndStartAtOneTwoZero() {
            var presets = model.GetStructures();
            Assert.AreEqual(3, presets.Count);
            CollectionAssert.AreEqual(new[] { 15, 12, 20 }, presets.Select(item => item.levels.Count));
            foreach (var item in presets) {
                var first = item.levels[0];
                Assert.AreEqual((1, 2, 0), (first.smallBlind, first.bigBlind, first.ante));
                Assert.IsTrue(item.levels.All(level => level.durationSeconds == 600));
            }
            Assert.IsTrue(presets.Take(2).SelectMany(item => item.levels).All(level => level.ante == 0));
            Assert.AreEqual(0, presets[2].levels[1].ante);
            Assert.IsTrue(presets[2].levels.Skip(2).All(level => level.ante == level.bigBlind));
        }

        [Test]
        public void AnnounceOnlyOnActualAdvanceAndCancelOnNavigation() {
            var announcements = new List<string>();
            var stops = 0;
            model.roundAdvanced += level => announcements.Add(BlindAnnouncement.Recording(level));
            model.roundExited += () => stops++;
            model.Start();
            model.Tick(599);
            model.Pause();
            model.Start();
            Assert.IsEmpty(announcements);
            model.Tick(1);
            model.MoveToNextRound();
            CollectionAssert.AreEqual(new[] { "2_4_0", "3_6_0" }, announcements);
            model.MoveToPreviousRound();
            model.Reset();
            model.SelectStructure("Turbo - No Ante");
            Assert.AreEqual(3, stops);
            Assert.AreEqual(2, announcements.Count);
            for (var i = 0; i < 12; i++) {
                model.MoveToNextRound();
            }
            Assert.IsTrue(model.GetSnapshot().isFinished);
            Assert.AreEqual(4, stops);
            Assert.AreEqual(13, announcements.Count);
        }

        [Test]
        public void SelectingAnotherStructurePersistsAndResetsTimer() {
            var other = model.GetStructures()[1];
            model.MoveToNextRound();
            model.Start();
            model.Tick(35);
            model.SelectStructure(other.name);
            var snapshot = model.GetSnapshot();
            Assert.AreEqual(0, snapshot.currentRoundIndex);
            Assert.AreEqual(600, snapshot.remainingSeconds);
            Assert.IsFalse(snapshot.isRunning);
            Assert.AreEqual(other.name, Reload().ActiveName);
        }

        [Test]
        public void SaveAsThenRenameKeepsOriginalAndRestoresEditedStructure() {
            var original = model.ActiveName;
            var draft = model.GetEditableStructure(original);
            model.MoveToNextRound();
            draft.name = " 週末の会 ";
            draft.levels[0].smallBlind = 5;
            model.SaveStructure(original, draft, asCopy: true);
            Assert.AreEqual(0, model.GetSnapshot().currentRoundIndex);
            draft.levels[0].smallBlind = 100;
            model = Reload();
            Assert.AreEqual("週末の会", model.ActiveName);
            Assert.AreEqual(5, model.GetSnapshot().currentLevel.smallBlind);
            Assert.AreEqual(1, model.GetEditableStructure(original).levels[0].smallBlind);
            model.SelectStructure(original);
            model.MoveToNextRound();
            var renamed = model.GetEditableStructure("週末の会");
            renamed.name = "日曜";
            model.SaveStructure("週末の会", renamed);
            Assert.AreEqual(0, model.GetSnapshot().currentRoundIndex);
            model = Reload();
            Assert.AreEqual("日曜", model.ActiveName);
            Assert.AreEqual(4, model.GetStructures().Count);
            Assert.IsFalse(model.GetStructures().Any(item => item.name == "週末の会"));
        }

        [Test]
        public void UpdateActiveKeepsRoundAndReloadsEditedDuration() {
            model.MoveToNextRound();
            var edited = model.GetEditableStructure(model.ActiveName);
            edited.levels[1].durationSeconds = 240;
            model.SaveStructure(model.ActiveName, edited);
            Assert.AreEqual(1, model.GetSnapshot().currentRoundIndex);
            Assert.AreEqual(240, model.GetSnapshot().remainingSeconds);
            Assert.AreEqual(240, Reload().GetSnapshot().structure.levels[1].durationSeconds);
        }

        [Test]
        public void RejectsEmptyOrDuplicateNamesAndProtectsActiveStructure() {
            var current = model.ActiveName;
            var draft = model.GetEditableStructure(null);
            Assert.Throws<ArgumentException>(() => model.SaveStructure(null, draft));
            draft.name = "  " + current.ToLowerInvariant() + "  ";
            Assert.Throws<ArgumentException>(() => model.SaveStructure(current, draft, asCopy: true));
            Assert.Throws<ArgumentException>(() => model.SaveStructure(null, draft));
            Assert.Throws<ArgumentException>(() => model.DeleteStructure(current));
            model.DeleteStructure(model.GetStructures()[1].name);
            Assert.AreEqual(2, Reload().GetStructures().Count);
            Assert.AreEqual(current, Reload().ActiveName);
        }

        [Test]
        public void SavingAnotherStructureWithoutUsingItFirstMakesItActive() {
            var other = model.GetStructures()[2];
            other.levels[0].bigBlind = 4;
            model.SaveStructure(other.name, other);
            var restarted = Reload();
            Assert.AreEqual(other.name, restarted.ActiveName);
            Assert.AreEqual(4, restarted.GetSnapshot().currentLevel.bigBlind);
        }

        [Test]
        public void LegacyFileRemainsSelectedAndIsPreservedAfterSwitching() {
            File.WriteAllText(Path.Combine(directory, "blind-structure.json"),
                "{\"levels\":[{\"durationSeconds\":420,\"smallBlind\":10,\"bigBlind\":20,\"ante\":5}]}");
            model = Reload();
            Assert.AreEqual("My Structure", model.ActiveName);
            Assert.AreEqual(4, model.GetStructures().Count);
            model.SelectStructure(model.GetStructures()[1].name);
            var previous = Reload().GetEditableStructure("My Structure").levels.Single();
            Assert.AreEqual((420, 10, 20, 5), (previous.durationSeconds, previous.smallBlind, previous.bigBlind, previous.ante));
        }

        [Test]
        public void FailedWriteKeepsRunningStructureAndSelection() {
            Directory.CreateDirectory(Path.Combine(directory, "blind-structure.json.tmp"));
            var original = model.ActiveName;
            model.Start();
            Assert.Catch<Exception>(() => model.SelectStructure(model.GetStructures()[1].name));
            Assert.AreEqual(original, model.ActiveName);
            Assert.IsTrue(model.GetSnapshot().isRunning);
        }
    }
}
