using System.Collections.Generic;
using System.Linq;
using MineDemo.Progression;
using MineDemo.Restaurant;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MineDemo.World
{
    public static class ChapterOne
    {
        public sealed class Milestone
        {
            public int number;
            public string title;
            public string[] recipes;
            public string hint;
        }

        public static readonly Milestone[] Milestones =
        {
            new Milestone { number = 1, title = "Bữa tối do chính cháu mang về", recipes = new[] { "forest_greens_soup" }, hint = "bán 2 suất Thỏ nướng, ông sẽ dạy" },
            new Milestone { number = 2, title = "Một vị khách quay lại", recipes = new[] { "sauteed_common_mushroom" }, hint = "ghé nhà hàng, khách quen hỏi món mới" },
            new Milestone { number = 3, title = "Món ăn hồi nhỏ", recipes = new[] { "forest_egg_greens" }, hint = "mang 2 trứng gà rừng về cho bà" },
            new Milestone { number = 4, title = "Một bữa ăn đổi lấy đầu mối", recipes = new[] { "roasted_sparrow", "mixed_forest_berries" }, hint = "mang chim sẻ và quả rừng về" },
            new Milestone { number = 5, title = "Đủ sức mang một bữa ngon về", recipes = new[] { "venison_pan_seared" }, hint = "mang thịt hươu về cho ông" },
            new Milestone { number = 6, title = "Lần đầu tự bảo vệ mình", recipes = new[] { "herb_roasted_boar" }, hint = "né và săn được lợn rừng" },
            new Milestone { number = 7, title = "Dấu đường ông từng tìm", recipes = new[] { "venison_forest_mushroom", "seared_white_mushroom" }, hint = "ghi lại dấu khắc ở Cây cổ thụ" },
            new Milestone { number = 8, title = "Một người bạn, một trang sổ", recipes = new[] { "mint_chicken", "berry_glazed_blue_jay" }, hint = "lấy cuốn sổ cũ ở sân nhà bỏ hoang" },
            new Milestone { number = 9, title = "Chuẩn bị bữa tiệc, tiến gần sự thật", recipes = new[] { "premium_greens_salad", "rosemary_venison" }, hint = "chuẩn bị thực đơn bữa tiệc" },
            new Milestone { number = 10, title = "Bữa tiệc của người thợ săn", recipes = new[] { "hunters_feast" }, hint = "lấy bản chà ở phế tích" },
        };
        public const string BearStew = "bear_mushroom_stew";
        public const int Built = 10;

        public const string M1Rabbit = "m01.grilled_rabbit";
        public const string M1FirstShift = "m01.first_shift";
        public const string M1Soup = "m01.soup";
        public const string M1Dinner = "m01.dinner";
        public const string M1Done = "m01.done";
        public const string M1DoneDay = "m01.done_day";
        public const int M1RabbitGoal = 2;

        public const string M2Lesson = "m02.lesson";
        public const string M2Done = "m02.done";
        public const string M3Lesson = "m03.lesson";
        public const string M3Done = "m03.done";
        public const string M4Lesson = "m04.lesson";
        public const string M4SailorFed = "m04.sailor_fed";
        public const string M4Clue = "m04.clue";
        public const string M4Done = "m04.done";
        public const string Regular = "regular", Sailor = "sailor";
        public const string M5Lesson = "m05.lesson";
        public const string M5Done = "m05.done";
        public const string M6Lesson = "m06.lesson";
        public const string M6Return = "m06.return";
        public const string M6Done = "m06.done";
        public const string M7Mark = "m07.mark";
        public const string M7MarkTold = "m07.mark_told";
        public const string M7Lesson = "m07.lesson";
        public const string M7Done = "m07.done";
        public const string M8Guard = "m08.guard";
        public const string M8Cookbook = "m08.cookbook";
        public const string M8CookbookTold = "m08.cookbook_told";
        public const string M8Done = "m08.done";
        public const string M9Lesson = "m09.lesson";
        public const string M9Done = "m09.done";
        public const string M10Rubbing = "m10.rubbing";
        public const string M10RubbingTold = "m10.rubbing_told";
        public const string M10Feast = "m10.feast";
        public const string M10Done = "m10.done";
        public const string M10ShiftDay = "m10.shift_day";
        public const string M10ShiftFeast = "m10.shift.feast", M10ShiftGreens = "m10.shift.greens", M10ShiftFruit = "m10.shift.fruit";
        public static readonly string[] GreensDishes = { "forest_greens_soup", "premium_greens_salad", "sauteed_common_mushroom", "seared_white_mushroom" };
        public static readonly string[] FruitDishes = { "mixed_forest_berries" };
        public const int ChapterDone = 11;

        public const string DogFound = "dog.found";
        public const string DogWolves = "dog.wolves";
        public const string DogHealed = "dog.healed";
        public const string DogHome = "dog.home";
        public const string DogHomeDay = "dog.home_day";
        public const string DogWelcomed = "dog.welcomed";
        public const string DogRested = "dog.rested";
        public static string DogWolfDown(string spawnKey) => "dog.wolf_down." + spawnKey;

        static readonly Dictionary<int, (string id, int n)[]> Bring = new Dictionary<int, (string, int)[]>
        {
            [2] = new[] { ("rabbit_meat", 4), ("common_mushroom", 2), ("fragrant_herb", 1) },
            [3] = new[] { ("wild_egg", 2), ("chicken_meat", 2), ("fragrant_herb", 1) },
            [4] = new[] { ("bird_meat", 2), ("raspberry", 2), ("blueberry", 2) },
            [5] = new[] { ("venison", 3), ("white_mushroom", 2), ("woodland_herb", 1) },
            [6] = new[] { ("boar_meat", 2), ("woodland_herb", 1) },
            [7] = new[] { ("forest_mushroom", 2), ("rosemary", 1), ("woodland_herb", 1) },
            [8] = new[] { ("forest_mushroom", 2) },
            [9] = new[] { ("venison", 3), ("premium_greens", 2), ("rosemary", 1), ("redcurrant", 1) },
        };
        static readonly Dictionary<int, (string id, int n)[]> Sell = new Dictionary<int, (string, int)[]>
        {
            [2] = new[] { ("rabbit_skewer", 1), ("sauteed_common_mushroom", 1) },
            [3] = new[] { ("forest_egg_greens", 1), ("roast_chicken", 1) },
            [4] = new[] { ("roasted_sparrow", 1), ("mixed_forest_berries", 1) },
            [5] = new[] { ("venison_pan_seared", 1), ("rabbit_mushroom_stew", 1) },
            [6] = new[] { ("boar_steak", 1) },
            [7] = new[] { ("venison_forest_mushroom", 1) },
            [8] = new[] { ("mint_chicken", 1) },
            [9] = new[] { ("premium_greens_salad", 1), ("rosemary_venison", 1) },
        };
        static string BringKey(int m, string id) => $"m0{m}.bring.{id}";
        static string SoldKey(int m, string id) => $"m0{m}.sold.{id}";

        static GameSession Game => GameSession.Instance;
        public static Milestone Current => Game != null ? Milestones.FirstOrDefault(m => m.number == Game.StoryMilestone) : null;
        public static int Today { get { var clock = Object.FindAnyObjectByType<HubTimeOfDay>(); return clock != null ? clock.Day : 1; } }
        public static event System.Action<int> Completed;

        public static bool BringActive(int m)
        {
            var g = Game;
            if (g == null || g.StoryMilestone != m) return false;
            return m == 2 ? g.HasStoryFlag(M2Lesson) : m == 3 || m == 4 && !g.HasStoryFlag(M4Lesson) || m >= 5 && m <= 9;
        }

        public static void CountStock()
        {
            var g = Game;
            if (g == null || !Bring.TryGetValue(g.StoryMilestone, out var goals) || !BringActive(g.StoryMilestone)) return;
            bool changed = false;
            foreach (var (id, need) in goals)
            {
                int have = Mathf.Min(need, g.Inventory.GetQuantity(id) + g.Pantry.GetQuantity(id) + g.Storage.GetQuantity(id));
                string key = BringKey(g.StoryMilestone, id);
                if (have > g.StoryCount(key)) { g.AddStoryCount(key, have - g.StoryCount(key)); changed = true; }
            }
            if (changed) { Advance(); SaveGame.Save(); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneUnloaded -= Unloaded; SceneManager.sceneUnloaded += Unloaded;
        }
        static void Unloaded(Scene s) { if (s.name == "HuntScene") CountStock(); }

        public static int Brought(int m) => Bring.TryGetValue(m, out var goals) && Game != null ? goals.Sum(x => Mathf.Min(x.n, Game.StoryCount(BringKey(m, x.id)))) : 0;
        public static int BringGoal(int m, params string[] only) => Bring.TryGetValue(m, out var goals) ? goals.Where(x => only.Length == 0 || only.Contains(x.id)).Sum(x => x.n) : 0;
        public static int BroughtOf(int m, params string[] only) => Bring.TryGetValue(m, out var goals) && Game != null ? goals.Where(x => only.Length == 0 || only.Contains(x.id)).Sum(x => Mathf.Min(x.n, Game.StoryCount(BringKey(m, x.id)))) : 0;
        public static bool BroughtAll(int m, params string[] only) => BroughtOf(m, only) >= BringGoal(m, only);
        public static int Sold(int m) => Sell.TryGetValue(m, out var goals) && Game != null ? goals.Sum(x => Mathf.Min(x.n, Game.StoryCount(SoldKey(m, x.id)))) : 0;
        public static bool SoldAll(int m) => Sell.TryGetValue(m, out var goals) && Sold(m) >= goals.Sum(x => x.n);

        public static void DishSold(RecipeDefinition recipe)
        {
            var g = Game;
            if (g == null || recipe == null) return;
            if (g.StoryMilestone == 1 && recipe.Id == "grilled_rabbit" && !g.HasStoryFlag(M1Soup) && g.StoryCount(M1Rabbit) < M1RabbitGoal) g.AddStoryCount(M1Rabbit);
            int m = g.StoryMilestone;
            bool counting = m == 2 ? g.HasStoryFlag(M2Lesson) : m >= 3 && m <= 9;
            if (counting && Sell.TryGetValue(m, out var goals))
                foreach (var (id, need) in goals)
                    if (id == recipe.Id && g.StoryCount(SoldKey(m, id)) < need) { g.AddStoryCount(SoldKey(m, id)); Advance(); }
            if (m == 10 && g.HasStoryFlag(M10Rubbing) && !g.HasStoryFlag(M10Feast))
            {
                if (g.StoryCount(M10ShiftDay) != Today)
                {
                    g.StoryCounters[M10ShiftDay] = Today;
                    g.StoryCounters[M10ShiftFeast] = g.StoryCounters[M10ShiftGreens] = g.StoryCounters[M10ShiftFruit] = 0;
                }
                string key = recipe.Id == "hunters_feast" ? M10ShiftFeast : GreensDishes.Contains(recipe.Id) ? M10ShiftGreens : FruitDishes.Contains(recipe.Id) ? M10ShiftFruit : null;
                if (key != null) g.AddStoryCount(key);
                if (FeastSold(M10ShiftFeast) >= 2 && FeastSold(M10ShiftGreens) >= 1 && FeastSold(M10ShiftFruit) >= 1 && g.SetStoryFlag(M10Feast)) SaveGame.Save();
            }
        }
        public static int FeastSold(string key) => Game == null || Game.StoryCount(M10ShiftDay) != Today ? 0 : Game.StoryCount(key);

        public static void ShiftClosed(bool practice)
        {
            var g = Game;
            if (g == null || practice) return;
            g.SetStoryFlag(M1FirstShift);
        }

        public static string GuestWanted
        {
            get
            {
                var g = Game;
                if (g == null) return null;
                if (g.StoryMilestone == 2 && g.HasStoryFlag(M2Lesson) && g.StoryCount(SoldKey(2, "sauteed_common_mushroom")) < 1) return Regular;
                if (g.StoryMilestone == 4 && !g.HasStoryFlag(M4SailorFed) && !g.HasStoryFlag(M4Clue)) return Sailor;
                return null;
            }
        }
        public static string GuestName(string guest) => guest == Sailor ? "Khách đi biển" : guest == Regular ? "Khách quen" : null;
        public static string GuestFavourite(string guest) => guest == Regular ? "sauteed_common_mushroom" : null;

        public static void GuestPaid(string guest)
        {
            var g = Game;
            if (g == null || guest != Sailor || g.StoryMilestone != 4) return;
            if (g.SetStoryFlag(M4SailorFed)) SaveGame.Save();
        }

        public static bool SoupDue => Game != null && Game.StoryMilestone == 1 && !Game.HasStoryFlag(M1Soup) && Game.StoryCount(M1Rabbit) >= M1RabbitGoal;
        public static bool DinnerDue => Game != null && Game.StoryMilestone == 1 && !Game.HasStoryFlag(M1Dinner) && Game.HasStoryFlag(M1FirstShift);
        public static bool RegularDue => Game != null && Game.StoryMilestone == 2 && !Game.HasStoryFlag(M2Lesson) && Today > Game.StoryCount(M1DoneDay);
        public static bool EggWishDue => Game != null && Game.StoryMilestone == 2 && Game.HasStoryFlag(M2Lesson) && !Game.HasStoryFlag(M2Done) && BroughtAll(2) && SoldAll(2);
        public static bool EggLessonDue => Game != null && Game.StoryMilestone == 3 && !Game.HasStoryFlag(M3Lesson) && BroughtAll(3, "wild_egg");
        public static bool LetterDue => Game != null && Game.StoryMilestone == 3 && Game.HasStoryFlag(M3Lesson) && !Game.HasStoryFlag(M3Done) && BroughtAll(3) && SoldAll(3);
        public static bool SparrowLessonDue => Game != null && Game.StoryMilestone == 4 && !Game.HasStoryFlag(M4Lesson) && BroughtAll(4);
        public static bool SailorTalkDue => Game != null && Game.StoryMilestone == 4 && Game.HasStoryFlag(M4SailorFed) && !Game.HasStoryFlag(M4Clue);
        static bool At(int m) => Game != null && Game.StoryMilestone == m;
        static bool Flag(string f) => Game != null && Game.HasStoryFlag(f);
        public static bool VenisonLessonDue => At(5) && !Flag(M5Lesson) && BroughtOf(5, "venison") >= 1;
        public static bool BoarLessonDue => At(6) && !Flag(M6Lesson) && Game.BoarDodgeDone && BroughtAll(6, "boar_meat");
        public static bool ReturnTalkDue => At(6) && Flag(M6Lesson) && Flag(M6Return) && !Flag(M6Done) && BroughtAll(6) && SoldAll(6);
        public static bool MarkTalkDue => At(7) && Flag(M7Mark) && !Flag(M7MarkTold);
        public static bool MushroomLessonDue => At(7) && Flag(M7Mark) && !Flag(M7Lesson) && BroughtAll(7);
        public static bool CookbookTalkDue => At(8) && Flag(M8Cookbook) && !Flag(M8CookbookTold);
        public static bool DiaryTalkDue => At(8) && Flag(M8Cookbook) && !Flag(M8Done) && BroughtAll(8) && SoldAll(8);
        public static bool MenuLessonDue => At(9) && !Flag(M9Lesson) && BroughtAll(9);
        public static bool CompareTalkDue => At(9) && Flag(M9Lesson) && !Flag(M9Done) && SoldAll(9);
        public static bool RubbingTalkDue => At(10) && Flag(M10Rubbing) && !Flag(M10RubbingTold);
        public static bool FeastTalkDue => At(10) && Flag(M10Feast) && !Flag(M10Done);
        public static bool DogOpen => Game != null && Game.StoryMilestone >= 6 && Game.BoarDodgeDone && !Flag(DogHealed);
        public static bool DogWelcomeDue => Flag(DogHome) && !Flag(DogWelcomed);
        public static bool DogMorningDue => Flag(DogWelcomed) && !Flag(DogRested) && Today > Game.StoryCount(DogHomeDay);

        public static bool ReturnFound()
        {
            var g = Game;
            if (g == null || g.StoryMilestone < 5 || g.StoryMilestone > 6 || !g.SetStoryFlag(M6Return)) return false;
            SaveGame.Save(); Advance();
            return true;
        }
        public static bool MarkRecorded()
        {
            if (!At(7) || !Game.SetStoryFlag(M7Mark)) return false;
            SaveGame.Save();
            return true;
        }
        public static bool GuardDown()
        {
            if (!At(8) || !Game.SetStoryFlag(M8Guard)) return false;
            SaveGame.Save();
            return true;
        }
        public static bool CookbookTaken()
        {
            if (!At(8) || !Flag(M8Guard) || !Game.SetStoryFlag(M8Cookbook)) return false;
            Game.AddStoryItem(StoryItems.OldCookbook);
            SaveGame.Save();
            return true;
        }
        public static bool RubbingTaken()
        {
            if (!At(10) || !Game.SetStoryFlag(M10Rubbing)) return false;
            Game.AddStoryItem(StoryItems.RuinRubbing);
            SaveGame.Save();
            return true;
        }
        public static void CookbookRecipes()
        {
            Teach("mint_chicken", "Chép trong cuốn sổ cũ ở nhà bỏ hoang");
            Teach("berry_glazed_blue_jay", "Chép trong cuốn sổ cũ ở nhà bỏ hoang");
        }
        public static void FeastRecipe() => Teach("hunters_feast", "Mở khi cháu tới phế tích cuối rừng");

        static bool Mark(string flag) { if (Game == null || !Game.SetStoryFlag(flag)) return false; SaveGame.Save(); return true; }
        public static bool DogSeen() => DogOpen && Mark(DogFound);
        public static bool DogWolvesDown() => DogOpen && Mark(DogWolves);
        public static bool DogBandaged() => Flag(DogWolves) && Mark(DogHealed);
        public static bool DogCameHome()
        {
            if (!Flag(DogHealed) || Flag(DogHome)) return false;
            Game.StoryCounters[DogHomeDay] = Today;
            return Mark(DogHome);
        }

        public static void Advance()
        {
            var g = Game;
            if (g == null) return;
            int was = g.StoryMilestone;
            if (g.StoryMilestone == 1 && g.HasStoryFlag(M1Soup) && g.HasStoryFlag(M1Dinner) && g.SetStoryFlag(M1Done))
            { g.StoryCounters[M1DoneDay] = Today; g.StoryMilestone = 2; }
            if (g.StoryMilestone == 2 && g.HasStoryFlag(M2Done)) g.StoryMilestone = 3;
            if (g.StoryMilestone == 3 && g.HasStoryFlag(M3Done)) g.StoryMilestone = 4;
            if (g.StoryMilestone == 4 && g.HasStoryFlag(M4Lesson) && g.HasStoryFlag(M4Clue) && SoldAll(4) && g.SetStoryFlag(M4Done)) g.StoryMilestone = 5;
            if (g.StoryMilestone == 5 && g.HasStoryFlag(M5Lesson) && BroughtAll(5) && SoldAll(5) && g.SetStoryFlag(M5Done)) g.StoryMilestone = 6;
            if (g.StoryMilestone == 6 && g.HasStoryFlag(M6Done)) g.StoryMilestone = 7;
            if (g.StoryMilestone == 7 && g.HasStoryFlag(M7Lesson) && SoldAll(7) && g.SetStoryFlag(M7Done)) g.StoryMilestone = 8;
            if (g.StoryMilestone == 8 && g.HasStoryFlag(M8Done)) g.StoryMilestone = 9;
            if (g.StoryMilestone == 9 && g.HasStoryFlag(M9Done)) g.StoryMilestone = 10;
            if (g.StoryMilestone == 10 && g.HasStoryFlag(M10Done)) g.StoryMilestone = ChapterDone;
            g.NotifyStoryChanged();
            for (int m = was; m < g.StoryMilestone; m++) Completed?.Invoke(m);
            if (g.StoryMilestone != was) { SaveGame.Save(); CountStock(); }
        }

        static RecipeDefinition[] all;
        public static RecipeDefinition Recipe(string id)
        {
            all ??= Resources.LoadAll<RecipeDefinition>("EarlyGameRecipes");
            var r = all.FirstOrDefault(x => x != null && x.Id == id);
            if (r == null) r = Resources.FindObjectsOfTypeAll<RecipeDefinition>().FirstOrDefault(x => x != null && x.Id == id);
            return r;
        }

        public static bool Teach(string recipeId, string source)
        {
            var g = Game;
            if (g == null || !g.LearnRecipe(recipeId)) return false;
            SaveGame.Save();
            var recipe = Recipe(recipeId);
            if (recipe != null) RecipeUnlockCards.Show(recipe, source);
            return true;
        }

        public static string MenuHint
        {
            get
            {
                var g = Game; var m = Current;
                if (g == null || m == null || m.number > Built) return "";
                var next = m.recipes.Where(id => !g.KnowsRecipe(id)).Select(Recipe).Where(r => r != null).Take(2).ToArray();
                return next.Length == 0 ? "" : "Món sắp học: " + string.Join(", ", next.Select(r => r.DisplayName)) + " · " + m.hint;
            }
        }

        static string Name(string recipeId) { var r = Recipe(recipeId); return r != null ? r.DisplayName : recipeId; }

        public static (string title, string[] goals, bool[] done)? JournalPage
        {
            get
            {
                var g = Game;
                if (g == null) return null;
                if (g.StoryMilestone >= ChapterDone)
                    return ("Chương 1 · Hoàn thành", new[] { "Đã đi hết 10 mốc của chương 1", "Đầu mối chương sau: người giữ sổ ở cảng" }, new[] { true, true });
                if (g.StoryMilestone > Built) return null;
                string title = $"Mốc {g.StoryMilestone} · {Current?.title}";
                switch (g.StoryMilestone)
                {
                    case 1:
                    {
                        int sold = Mathf.Min(g.StoryCount(M1Rabbit), M1RabbitGoal);
                        bool soup = g.HasStoryFlag(M1Soup);
                        return (title,
                            new[] { $"Bán 2 suất Thỏ nướng ({(soup ? M1RabbitGoal : sold)}/{M1RabbitGoal})", "Ông dạy món Canh rau rừng", "Bữa cơm đầu tiên cùng ông bà" },
                            new[] { soup || sold >= M1RabbitGoal, soup, g.HasStoryFlag(M1Dinner) });
                    }
                    case 2:
                    {
                        string bring = $"Mang về 4 thịt thỏ, 2 nấm thường, 1 cỏ thơm ({Brought(2)}/{BringGoal(2)})";
                        string sell = $"Bán 1 {Name("rabbit_skewer")}, 1 {Name("sauteed_common_mushroom")} ({Sold(2)}/2)";
                        if (!g.HasStoryFlag(M2Lesson))
                            return (title, new[] { "Ghé nhà hàng: khách quen hỏi món mới", bring, sell }, new[] { false, false, false });
                        return (title, new[] { bring, sell, BagGoal(out bool bought) }, new[] { BroughtAll(2), SoldAll(2), bought });
                    }
                    case 3:
                    {
                        bool lesson = g.HasStoryFlag(M3Lesson);
                        return (title, new[]
                        {
                            lesson ? $"Bà dạy món {Name("forest_egg_greens")}" : $"Tìm 2 trứng gà rừng ở bụi rậm, mang về cho bà ({BroughtOf(3, "wild_egg")}/2)",
                            $"Mang về 2 thịt gà, 1 cỏ thơm ({BroughtOf(3, "chicken_meat", "fragrant_herb")}/3)",
                            $"Bán 1 {Name("forest_egg_greens")}, 1 {Name("roast_chicken")} ({Sold(3)}/2)"
                        }, new[] { lesson, BroughtAll(3, "chicken_meat", "fragrant_herb"), SoldAll(3) });
                    }
                    case 4:
                    {
                        bool lesson = g.HasStoryFlag(M4Lesson);
                        return (title, new[]
                        {
                            lesson ? "Đã học Chim sẻ nướng cỏ thơm, Quả rừng trộn (cần thêm cỏ thơm, dâu rừng)" : $"Mang về 2 thịt chim sẻ, 2 mâm xôi đỏ, 2 việt quất ({Brought(4)}/{BringGoal(4)})",
                            $"Bán 1 {Name("roasted_sparrow")}, 1 {Name("mixed_forest_berries")} ({Sold(4)}/2)",
                            g.HasStoryFlag(M4Clue) ? "Khách đi biển nhận ra dấu trong thư" : "Mời khách đi biển một bữa, hỏi dấu trong bản sao thư"
                        }, new[] { lesson, SoldAll(4), g.HasStoryFlag(M4Clue) });
                    }
                    case 5:
                        return (title, new[]
                        {
                            $"Mang về 3 thịt hươu, 2 nấm trắng, 1 thảo mộc ({Brought(5)}/{BringGoal(5)})",
                            $"Bán 1 {Name("venison_pan_seared")}, 1 {Name("rabbit_mushroom_stew")} ({Sold(5)}/2)",
                            UpgradeGoal(UpgradeKind.Bow, "Cung", out bool bow)
                        }, new[] { BroughtAll(5), SoldAll(5), bow });
                    case 6:
                        return (title, new[]
                        {
                            "Né một cú lao của lợn rừng (Shift)",
                            $"2 thịt lợn rừng, 1 thảo mộc ({Brought(6)}/{BringGoal(6)}) · bán 1 {Name("boar_steak")} ({Sold(6)}/1)",
                            "Tìm điểm về 600 m trong rừng"
                        }, new[] { g.BoarDodgeDone, BroughtAll(6) && SoldAll(6), g.HasStoryFlag(M6Return) });
                    case 7:
                        return (title, new[]
                        {
                            "Ghi lại dấu khắc ở Cây cổ thụ (600-700 m)",
                            $"Mang về 2 nấm rừng, 1 hương thảo, 1 thảo mộc ({Brought(7)}/{BringGoal(7)})",
                            $"Bán 1 {Name("venison_forest_mushroom")} (cần 2 thịt hươu) ({Sold(7)}/1)"
                        }, new[] { g.HasStoryFlag(M7Mark), BroughtAll(7), SoldAll(7) });
                    case 8:
                        return (title, new[]
                        {
                            "Hạ con xương canh cửa nhà bỏ hoang (700-800 m)",
                            "Lấy cuốn sổ cũ ở sân nhà bỏ hoang",
                            $"Mang về 2 nấm rừng ({Brought(8)}/2) · bán 1 {Name("mint_chicken")} ({Sold(8)}/1)"
                        }, new[] { g.HasStoryFlag(M8Guard), g.HasStoryFlag(M8Cookbook), BroughtAll(8) && SoldAll(8) });
                    case 9:
                    {
                        bool lesson = g.HasStoryFlag(M9Lesson);
                        return (title, new[]
                        {
                            $"Mang về 3 thịt hươu, 2 rau dại quý, 1 hương thảo, 1 lý chua ({Brought(9)}/{BringGoal(9)})",
                            lesson ? $"Đã học {Name("premium_greens_salad")}, {Name("rosemary_venison")}" : "Về nhà: ông bà dạy 2 món cho thực đơn tiệc",
                            $"Bán 1 {Name("premium_greens_salad")}, 1 {Name("rosemary_venison")} ({Sold(9)}/2)"
                        }, new[] { BroughtAll(9), lesson, SoldAll(9) });
                    }
                    case 10:
                    {
                        bool feast = g.HasStoryFlag(M10Feast);
                        int Of(string key, int need) => feast ? need : Mathf.Min(need, FeastSold(key));
                        return (title, new[]
                        {
                            "Tới phế tích cuối rừng (điểm về 1000 m), chà lại dấu khắc",
                            $"Trong một ca: 2 {Name("hunters_feast")} ({Of(M10ShiftFeast, 2)}/2), 1 món rau ({Of(M10ShiftGreens, 1)}/1), 1 món quả ({Of(M10ShiftFruit, 1)}/1)",
                            "Về nhà mừng bữa tiệc cùng ông bà"
                        }, new[] { g.HasStoryFlag(M10Rubbing), feast, g.HasStoryFlag(M10Done) });
                    }
                }
                return null;
            }
        }

        static string BagGoal(out bool bought) => UpgradeGoal(UpgradeKind.Backpack, "Balo", out bought);
        static string UpgradeGoal(UpgradeKind kind, string name, out bool bought)
        {
            bought = false;
            var g = Game;
            if (g == null) return $"Tùy chọn: dành tiền nâng {name}";
            try
            {
                int level = g.Upgrades.GetLevel(kind);
                bought = level >= 2;
                if (bought) return $"Tùy chọn: đã nâng {name} ở thợ rèn";
                var cost = g.Upgrades.GetDefinition(kind).CostToLevel(level + 1);
                return cost != null ? $"Tùy chọn: dành tiền nâng {name} ({Mathf.Min(g.CurrentCoins, cost.Coins)}/{cost.Coins} vàng)" : $"Tùy chọn: dành tiền nâng {name}";
            }
            catch (KeyNotFoundException) { return $"Tùy chọn: dành tiền nâng {name}"; }
        }

        public static int KnownDishes => Game == null ? 0 : Game.KnownRecipes.Count;
        public static IEnumerable<string> StoryRecipes => Milestones.SelectMany(m => m.recipes).Append(BearStew);
    }
}
