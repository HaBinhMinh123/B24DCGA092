namespace MineDemo.Progression
{
    public static class StoryItems
    {
        public const string Jade = "story.jade";
        public const string LetterCopy = "story.letter_copy";
        public const string StreamNotes = "story.stream_notes";
        public const string OldCookbook = "story.old_cookbook";
        public const string RuinRubbing = "story.ruin_rubbing";

        public sealed class Info
        {
            public string id, title, origin, description;
        }

        static readonly Info[] all =
        {
            new Info
            {
                id = Jade, title = "Ngọc lục", origin = "Ông trao ở bến đảo, ngày đầu tiên",
                description = "Viên ngọc của ba mẹ cháu để lại, ông giữ hộ 18 năm, giờ trả lại cho cháu."
            },
            new Info
            {
                id = LetterCopy, title = "Bản sao lá thư cũ", origin = "Ông đưa sau ca bán món trứng của bà",
                description = "Ông chép lại lá thư cũ nhắc tới chiếc vòng của cháu, giữ nguyên dấu vẽ ở góc thư. " +
                              "Ông dặn: gặp người từng đi biển thì hỏi xem họ có nhận ra dấu ấy không."
            },
            new Info
            {
                id = StreamNotes, title = "Ghi chép tuyến suối", origin = "Khách đi biển kể sau bữa ăn ở quán",
                description = "Người khách từng chở đồ cho đoàn dùng dấu ấy: họ đi theo tuyến suối, rồi rẽ vào nhánh có cây cổ thụ. " +
                              "Ông dặn làm quen đường suối trước, đi xa phải biết cả đường về."
            },
            new Info
            {
                id = OldCookbook, title = "Sổ công thức cũ", origin = "Lấy ở sân nhà bỏ hoang, 700-800 m",
                description = "Cuốn sổ ẩm mốc còn đọc được: món Gà bạc hà rừng, Chim giẻ cùi sốt mâm xôi và một trang nhật ký tuyến đi. " +
                              "Dấu vẽ trong sổ khớp với thư cũ; trang cuối chỉ tới dấu vách ở phế tích cuối rừng."
            },
            new Info
            {
                id = RuinRubbing, title = "Bản chà dấu phế tích", origin = "Chà ở phế tích cuối rừng, điểm về 1000 m",
                description = "Tờ giấy chà lại dấu khắc trên vách phế tích. Dấu trùng với trang nhật ký trong sổ cũ và góc lá thư: " +
                              "cùng một đoàn đã đi qua đây. Phần sổ còn lại có lẽ đã theo đoàn ra cảng."
            },
        };

        public static Info Get(string id)
        {
            foreach (var i in all) if (i.id == id) return i;
            return null;
        }

        public static UnityEngine.Sprite Icon(string id)
        {
            var lib = MineDemo.UI.FeedbackUILibrary.Instance;
            if (lib == null) return null;
            return id == Jade ? lib.jadeIcon : id == LetterCopy || id == OldCookbook ? lib.letterIcon : id == StreamNotes || id == RuinRubbing ? lib.routeNotesIcon : null;
        }
    }
}
