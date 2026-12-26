using System.Collections.Generic;
using System.Globalization;

namespace BlindsUp.Domain {
    public static class BlindAnnouncement {
        public static string Recording(BlindLevel level) =>
            $"{level.smallBlind}_{level.bigBlind}_{level.ante}";

        public static List<string> Words(BlindLevel level) {
            var words = new List<string> { "up", "small" };
            AddNumber(words, level.smallBlind);
            words.Add("big");
            AddNumber(words, level.bigBlind);
            if (level.ante > 0) {
                words.Add(level.ante == level.bigBlind ? "anteAlso" : "ante");
                AddNumber(words, level.ante);
            }
            words.Add("end");
            return words;
        }

        // Japanese numbers group digits by ten-thousands. Each place has its
        // own recording so readings like sanbyaku and sanzen stay intact.
        private static void AddNumber(List<string> words, int value) {
            if (value == 0) {
                words.Add("0");
                return;
            }

            if (value >= 100000000) {
                AddGroup(words, value / 100000000);
                words.Add("oku");
            }
            var tenThousands = value / 10000 % 10000;
            if (tenThousands > 0) {
                AddGroup(words, tenThousands);
                words.Add("man");
            }
            AddGroup(words, value % 10000);
        }

        private static void AddGroup(List<string> words, int value) {
            for (var place = 1000; place > 0; place /= 10) {
                var amount = value / place * place;
                if (amount > 0) {
                    words.Add(amount.ToString(CultureInfo.InvariantCulture));
                    value -= amount;
                }
            }
        }
    }
}
