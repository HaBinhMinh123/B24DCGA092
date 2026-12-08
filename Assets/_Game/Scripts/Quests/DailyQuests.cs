using System.Collections.Generic;
using System.Linq;
using MineDemo.Mining;
using MineDemo.Progression;

namespace MineDemo.Quests
{
    public static class DailyQuests
    {
        public const int FirstDay = 2, Days = 4;
        public const string Prefix = "daily.";

        public static int PeriodOf(int day) => day < FirstDay ? -1 : (day - FirstDay) / Days;
        public static int FirstDayOf(int period) => FirstDay + period * Days;
        public static int LastDayOf(int period) => FirstDayOf(period) + Days - 1;

        readonly struct Template
        {
            public readonly string giver, item, title, text, thanks; public readonly int min, max, coinsEach, xpEach;
            public Template(string giver, string item, int min, int max, int coinsEach, int xpEach, string title, string text, string thanks)
            { this.giver = giver; this.item = item; this.min = min; this.max = max; this.coinsEach = coinsEach; this.xpEach = xpEach; this.title = title; this.text = text; this.thanks = thanks; }
        }

        static readonly Template[] Pool =
        {
            new Template("ba_lan", "wild_mint", 3, 5, 8, 3, "Bạc hà cho ấm trà của bà Lan", "Bà Lan pha trà bạc hà mỗi chiều mà vườn nhà hết lá rồi.",
                "Thơm quá cháu ơi, chiều nay bà mời cả xóm uống trà."),
            new Template("ba_lan", "white_mushroom", 2, 4, 12, 4, "Nấm trắng cho bà Lan", "Bà Lan nhớ món nấm trắng xào ngày xưa ông nhà hay làm.",
                "Đúng vị ngày xưa… Cảm ơn cháu nhiều lắm."),
            new Template("be_na", "blueberry", 4, 6, 7, 3, "Việt quất cho bé Na", "Bé Na muốn làm mứt việt quất tặng mẹ.",
                "Anh giỏi quá! Em sẽ để dành cho anh một hũ mứt."),
            new Template("be_na", "raspberry", 4, 6, 7, 3, "Mâm xôi đỏ cho bé Na", "Bé Na nghe nói mâm xôi đỏ trong rừng ngọt lắm mà chưa được ăn bao giờ.",
                "Ngọt thật nè! Em cảm ơn anh nhiều!"),
            new Template("chu_tu", "rabbit_pelt", 2, 3, 20, 6, "Da thỏ cho chú Tư", "Chú Tư cần da thỏ để lót mũ mùa đông cho bọn trẻ trong làng.",
                "Da mềm lắm, đủ cho mấy cái mũ rồi. Cảm ơn cháu!"),
            new Template("chu_tu", "wolf_pelt", 1, 2, 45, 12, "Da sói cho chú Tư", "Chú Tư nhận may một chiếc áo choàng da sói cho bác Sáu đi biển.",
                "Tấm da này tốt thật. Cháu gan lắm đấy!"),
            new Template("co_hoa", "wild_greens", 4, 6, 6, 2, "Rau rừng cho cô Hoa", "Vườn rau của cô Hoa bị sâu ăn mất, cô cần ít rau rừng nấu bữa tối.",
                "Rau còn tươi nguyên! Cảm ơn cháu nhé."),
            new Template("co_hoa", "blackberry", 4, 6, 7, 3, "Mâm xôi đen cho cô Hoa", "Cô Hoa ngâm mâm xôi đen để dành cho mùa đông.",
                "Đủ một bình rồi. Cảm ơn cháu nhé!"),
            new Template("ong_bay", "fragrant_herb", 2, 4, 10, 3, "Cỏ thơm cho ông Bảy", "Ông Bảy đau lưng, cần cỏ thơm để đắp thuốc.",
                "Đắp vào là đỡ ngay. Hồi trẻ ông cũng hay đi hái cỏ này."),
            new Template("ong_bay", "venison", 2, 3, 22, 7, "Thịt hươu cho ông Bảy", "Ông Bảy thèm món hươu nướng như hồi còn đi săn.",
                "Đúng mùi ngày xưa rồi. Cảm ơn cháu!"),
            new Template("anh_hung", "boar_meat", 2, 3, 24, 7, "Thịt lợn rừng cho anh Hùng", "Anh Hùng sắp mở tiệc mừng nhà mới, cần thịt lợn rừng.",
                "Đủ cho cả tiệc rồi! Hôm đó em nhớ qua nhé."),
            new Template("anh_hung", "forest_mushroom", 3, 5, 9, 3, "Nấm rừng cho anh Hùng", "Anh Hùng muốn nấu lẩu nấm cho cả nhà.",
                "Nấm to thật! Cảm ơn em nhiều."),
            new Template("chi_mai", "wild_strawberry", 5, 7, 6, 2, "Dâu rừng làm bánh cho chị Mai", "Chị Mai làm bánh dâu cho phiên chợ mà hết dâu.",
                "Mai chị để phần em một cái bánh nhé!"),
            new Template("chi_mai", "wild_egg", 3, 4, 12, 4, "Trứng gà rừng cho chị Mai", "Chị Mai cần trứng gà rừng để làm bánh bông lan.",
                "Trứng to quá! Bánh mai sẽ xốp lắm đây."),
            new Template("bac_sau", "bird_meat", 2, 3, 14, 5, "Thịt chim cho bác Sáu", "Bác Sáu đi biển dài ngày, cần ít thịt chim phơi khô mang theo.",
                "Có cái này là bác yên tâm ra khơi rồi."),
            new Template("bac_sau", "common_mushroom", 4, 6, 7, 2, "Nấm cho bác Sáu", "Bác Sáu muốn nấu cháo nấm cho đám thợ đóng thuyền.",
                "Cháo nấm nóng hổi, mấy đứa thợ mừng lắm đấy."),
            new Template("ba_lan", "chicken_meat", 2, 3, 14, 5, "Thịt gà cho nồi canh bà Lan", "Bà Lan muốn nấu canh gà cho đứa cháu mới ốm dậy.",
                "Nồi canh này đủ cho thằng bé khỏe lại rồi. Cảm ơn cháu!"),
            new Template("co_hoa", "woodland_herb", 3, 4, 9, 3, "Thảo mộc cho cô Hoa", "Cô Hoa muốn ươm thử vài cây thảo mộc trong rừng ra vườn.",
                "Để cô trồng thử, lớn lên cô chia cho cháu."),
        };

        static readonly Dictionary<int, QuestDefinition[]> periods = new Dictionary<int, QuestDefinition[]>();
        static readonly Dictionary<string, QuestDefinition> made = new Dictionary<string, QuestDefinition>();

        public static IReadOnlyList<QuestDefinition> For(int period)
        {
            if (period < 0) return System.Array.Empty<QuestDefinition>();
            if (periods.TryGetValue(period, out var list)) return list;
            var rng = new System.Random(period * 7919 + 2026);
            int count = 3 + rng.Next(2);
            var order = Enumerable.Range(0, Pool.Length).Select(i => (i, key: rng.Next())).OrderBy(p => p.key).Select(p => p.i).ToArray();
            var picks = new List<QuestDefinition>(); var givers = new HashSet<string>(); var items = new HashSet<string>();
            foreach (int i in order)
            {
                if (picks.Count >= count) break;
                if (givers.Contains(Pool[i].giver) || items.Contains(Pool[i].item)) continue;
                var q = Make(period, i);
                if (q == null) continue;
                picks.Add(q); givers.Add(Pool[i].giver); items.Add(Pool[i].item);
            }
            return periods[period] = picks.ToArray();
        }

        public static IReadOnlyList<QuestDefinition> ForDay(int day) => For(PeriodOf(day));

        public static QuestDefinition Find(string id)
        {
            if (string.IsNullOrEmpty(id) || !id.StartsWith(Prefix)) return null;
            var parts = id.Substring(Prefix.Length).Split('.');
            return parts.Length == 2 && int.TryParse(parts[0], out int period) && int.TryParse(parts[1], out int index) ? Make(period, index) : null;
        }

        static QuestDefinition Make(int period, int index)
        {
            if (period < 0 || index < 0 || index >= Pool.Length) return null;
            string id = Prefix + period + "." + index;
            if (made.TryGetValue(id, out var known) && known != null) return known;
            var game = GameSession.EnsureInstance();
            var item = game != null && game.Configuration != null ? game.Configuration.FindResource(Pool[index].item) : null;
            if (item == null) return null;
            var t = Pool[index];
            var r = new System.Random(period * 131 + index * 977 + 7);
            int amount = t.min + r.Next(t.max - t.min + 1);
            int last = LastDayOf(period);
            var q = QuestDefinition.Make(id, t.title, $"{t.text} Việc hằng ngày: treo trên bảng đến hết ngày {last}.", t.giver, item, amount,
                10 + t.coinsEach * amount, 5 + t.xpEach * amount, t.thanks, FirstDayOf(period), last);
            made[id] = q;
            return q;
        }
    }
}
