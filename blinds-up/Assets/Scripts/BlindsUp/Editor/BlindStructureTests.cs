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
            Assert.AreEqual(4, presets.Count);
            CollectionAssert.AreEqual(new[] { 13, 8, 13, 8 }, presets.Select(item => item.levels.Count));
            foreach (var item in presets) {
                var first = item.levels[0];
                Assert.AreEqual((1, 2, 0), (first.smallBlind, first.bigBlind, first.ante));
                Assert.IsTrue(item.levels.All(level => level.durationSeconds == 600));
            }
            foreach (var preset in presets) {
                var previous = 0;
                for (var i = 0; i < preset.levels.Count; i++) {
                    var level = preset.levels[i];
                    Assert.Greater(level.smallBlind, previous);
                    Assert.AreEqual(level.smallBlind * 2, level.bigBlind);
                    var hasAnte = preset.name.EndsWith("Big Blind Ante") && i >= 2;
                    Assert.AreEqual(hasAnte ? level.bigBlind : 0, level.ante);
                    foreach (var amount in new[] { level.smallBlind, level.bigBlind, level.ante }) {
                        var chips = amount / 100 + amount % 100 / 25 + amount % 25 / 5 + amount % 5;
                        Assert.LessOrEqual(chips, 4, $"{preset.name} round {i + 1}");
                        if (level.smallBlind >= 5) Assert.AreEqual(0, amount % 5);
                        if (level.smallBlind >= 25) Assert.AreEqual(0, amount % 25);
                    }
                    previous = level.smallBlind;
                }
            }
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
            for (var i = 0; i < 8; i++) {
                model.MoveToNextRound();
            }
            Assert.IsTrue(model.GetSnapshot().isFinished);
            Assert.AreEqual(4, stops);
            Assert.AreEqual(9, announcements.Count);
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
            Assert.AreEqual(5, model.GetStructures().Count);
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
            Assert.AreEqual(3, Reload().GetStructures().Count);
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
        public void UpgradeOnlyReplacesUneditedPresetsAndAddsTurboAnteOnce() {
            var original = new BlindStructure("Standard - No Ante",
                new[] { 1, 2, 3, 4, 5, 7, 8, 10, 15, 20, 30, 40, 50, 60, 80 }
                    .Select(sb => new BlindLevel(600, sb, sb * 2, 0)));
            var edited = new BlindStructure("Turbo - No Ante",
                new[] { 1, 2, 3, 5, 10, 15, 25, 50, 75, 100, 150, 200 }
                    .Select(sb => new BlindLevel(600, sb, sb * 2, 0)));
            edited.levels[4].durationSeconds = 180;
            var old = new BlindStructureSaveData {
                activeName = edited.name,
                structures = new List<BlindStructure> { original, edited }
            };
            File.WriteAllText(Path.Combine(directory, "blind-structure.json"), UnityEngine.JsonUtility.ToJson(old));
            model = Reload();
            Assert.AreEqual(edited.name, model.ActiveName);
            Assert.AreEqual(180, model.GetSnapshot().structure.levels[4].durationSeconds);
            Assert.AreEqual(13, model.GetEditableStructure(original.name).levels.Count);
            Assert.AreEqual(3, model.GetStructures().Count);
            Assert.AreEqual(10, model.GetEditableStructure("Turbo - Big Blind Ante").levels[2].ante);
            model.DeleteStructure("Turbo - Big Blind Ante");
            Assert.AreEqual(2, Reload().GetStructures().Count);
        }

        [Test]
        public void LegacyFileRemainsSelectedAndIsPreservedAfterSwitching() {
            File.WriteAllText(Path.Combine(directory, "blind-structure.json"),
                "{\"levels\":[{\"durationSeconds\":420,\"smallBlind\":10,\"bigBlind\":20,\"ante\":5}]}");
            model = Reload();
            Assert.AreEqual("My Structure", model.ActiveName);
            Assert.AreEqual(5, model.GetStructures().Count);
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
