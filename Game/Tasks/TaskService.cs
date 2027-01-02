// ============================================================================
// Tệp: TaskService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý tiến trình nhiệm vụ: hội thoại nhiệm vụ, chuyển bước, cộng
//            tiến độ, nhận thưởng và dựng nội dung nhiệm vụ theo từng hành tinh.
// ============================================================================

using System.Text.Json;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Skills;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Tasks;

/// <summary>Kho lời thoại nhiệm vụ theo nguyên bản.</summary>
public static class TaskText
{
    public static readonly string[] TASK_0_0 =
    {
        "Hãy di chuyển đến nhà Gôhan, ông Gôhan đang chờ bạn ở đằng kia!",
        "Hãy di chuyển đến nhà Moori, ông Moori đang chờ bạn ở đằng kia!",
        "Hãy di chuyển đến nhà Broly, ông Paragus đang chờ bạn ở đằng kia!"
    };
    public const string TASK_0_2 = "Con mới đi đâu về thế? Con hãy đến rương đồ để lấy rada, sau đó lại thu hoạch những hạt đậu trên cây đậu thần đằng kia!";
    public const string TASK_0_5 = "Tốt lắm, Rada sẽ giúp con biết được HP và KI của mình ở góc trên màn hình của mình\nĐậu thần sẽ giúp con hồi phục hồi HP và KI khi con yếu đi";
    public static readonly string[] TASK_1_1 =
    {
        "Tốt lắm, con đã biết cách chiến đấu rồi đấy\nBây giờ con hãy đến Đồi hoa cúc, đánh bọn khủng long con mang về cho ta 10 cái đùi gà, chúng ta sẽ để dành ăn dần\nĐây là tấm bản đồ của vùng đất này, con có thể xem tìm đường tới đồi hoang\nCon có thể dùng đậu thần khi hết HP hoặc KI, bằng cách click vào nút có hình trái tim\nNhanh lên ta đói lắm rồi",
        "Tốt lắm, con đã biết cách chiến đấu rồi đấy\nBây giờ con hãy đến Đồi nấm tím, đánh bọn lợn lòi con mang về cho ta 10 cái đùi gà, chúng ta sẽ để dành ăn dần\nĐây là tấm bản đồ của vùng đất này, con có thể xem tìm đường tới đồi hoang\nCon có thể dùng đậu thần khi hết HP hoặc KI, bằng cách click vào nút có hình trái tim\nNhanh lên ta đói lắm rồi",
        "Tốt lắm, con đã biết cách chiến đấu rồi đấy\nBây giờ con hãy đến Đồi hoang, đánh bọn quỷ đất con mang về cho ta 10 cái đùi gà, chúng ta sẽ để dành ăn dần\nĐây là tấm bản đồ của vùng đất này, con có thể xem tìm đường tới đồi hoang\nCon có thể dùng đậu thần khi hết HP hoặc KI, bằng cách click vào nút có hình trái tim\nNhanh lên ta đói lắm rồi"
    };
    public static readonly string[] TASK_0_1 =
    {
        "ông Goohan đang chờ. Bạn hãy di chuyển đi đến và chạm nhanh 2 lần vào ông để trò chuyện",
        "ông Moori đang chờ. Bạn hãy di chuyển đi đến và chạm nhanh 2 lần vào ông để trò chuyện",
        "ông Paragus đang chờ. Bạn hãy di chuyển đi đến và chạm nhanh 2 lần vào ông để trò chuyện"
    };
    public const string TASK_2_1 = "Đùi gà đây rồi, tốt lắm, haha. Ta sẽ nướng tại đống lửa đằng kia, con có thể ăn bất cứ lúc nào con muốn";
    public static readonly string[] TASK_3_0 =
    {
        "Ta vừa nghe thấy 1 tiếng động lớn, dường như có 1 ngôi sao rơi tại Vách núi Aru, con hãy đến để kiểm tra xem\nCon cũng đã có thể bay được, nhưng nhớ là sẽ mất sức nếu bay nhiều đấy nhé!\nCon cũng có thể dùng tiềm năng bản thân để nâng HP, KI hoặc sức đánh",
        "Ta vừa nghe thấy 1 tiếng động lớn, dường như có 1 ngôi sao rơi tại Vách núi Moori, con hãy đến để kiểm tra xem\nCon cũng đã có thể bay được, nhưng nhớ là sẽ mất sức nếu bay nhiều đấy nhé!\nCon cũng có thể dùng tiềm năng bản thân để nâng HP, KI hoặc sức đánh",
        "Ta vừa nghe thấy 1 tiếng động lớn, dường như có 1 ngôi sao rơi tại Vách núi Kakarot, con hãy đến để kiểm tra xem\nCon cũng đã có thể bay được, nhưng nhớ là sẽ mất sức nếu bay nhiều đấy nhé!\nCon cũng có thể dùng tiềm năng bản thân để nâng HP, KI hoặc sức đánh"
    };
    public const string TASK_3_FINISH = "Có em bé trong phi thuyền rơi xuống à, ta cứ tưởng là sao băng\nTa sẽ đặt tên cho nó là Sôn Gô Ku, từ nay bây giờ nó sẽ là thành viên trong gia đình ta";
    public const string TASK_6_0 = "Ta mới nhận được tin có bầy mãnh thú xuất hiện tại Trạm phi thuyền\nBọn chúng vừa đổ bộ xuống Trái Đất để trả thù việc con cướp đi đùi gà của con chúng\nHãy dùng phi thuyền đến các hành tinh khác để giúp dân làng tại đó luôn né";
    public const string TASK_6_FINISH = "Con đã thực sự trưởng thành\nTa cho con cuốn bí kíp này để nâng cao võ học\nCon hãy dùng sức mạnh của mình để trừ gian diệt ác bảo vệ dân lành nhé";
    public const string TASK_7_0 = "Ta vừa được tin một bầy mãnh thú khác mạnh hơn vừa tới phá phách dân làng, con mau lên đường cứu mọi người đi";
    public const string TASK_7_2 = "Cảm ơn ngươi đã cứu ta. Ta sẽ sẵn sàng phục vụ nếu ngươi cần dùng vật dụng";
    public const string TASK_4_FINISH = "Cảm ơn con đã ủng hộ, chúc con có một trải nghiệm tốt";
    public const string TASK_7_3 = "Giỏi lắm con làm ta bất ngờ đấy";
    public static readonly string[] TASK_8_0 =
    {
        "Lúc con đi giúp dân làng đánh đuổi bọn siêu mãnh thú thì mẹ của chúng đã đến trộm mất viên ngọc rồng 7 sao của ta\nCon hãy tim chúng tại Vực maima, Namếc lấy lại ngọc đem về đây cho ta",
        "Lúc con đi giúp dân làng đánh đuổi bọn siêu mãnh thú thì mẹ của chúng đã đến trộm mất viên ngọc rồng 7 sao của ta\nCon hãy tim chúng tại Rừng thông Xayda, Xayda lấy lại ngọc đem về đây cho ta",
        "Lúc con đi giúp dân làng đánh đuổi bọn siêu mãnh thú thì mẹ của chúng đã đến trộm mất viên ngọc rồng 7 sao của ta\nCon hãy tim chúng tại Rừng Xương, Trái Đất lấy lại ngọc đem về đây cho ta"
    };
    public static readonly string[] TASK_8_1 =
    {
        "Con phi long mẹ này không giữ ngọc, hãy tìm con phi long mẹ khác",
        "Con quỷ bay mẹ này không giữ ngọc, hãy tìm con quỷ bay mẹ khác",
        "Con thằn lằn mẹ này không giữ ngọc, hãy tìm con thằn lằn mẹ khác"
    };
    public const string TASK_8_2 = "Con đã bao giờ nghe về giông thần chưa?\nTruyền thuyết kể rằng có 7 viên Ngọc rồng nằm dải rác khắp địa cầu\nNgười có được 7 viên ngọc này sẽ có thể triệu hồi Rông thần\nKhi Rồng thần xuất hiện, sẽ có 3 điều ước cho người đó\nTa được biết tại rừng Karin (Trái đất) có 1 viên ngọc rồng\nCon hãy tìm đem về cho ta nhé";
    public const string TASK_9_0 = "Hắn sắp đến đây, hãy giúp ta tiêu diệt hắn";
    public const string TASK_9_1 = "Hãy giúp ta tiêu diệt hắn";
    public const string TASK_9_3 = "Có phải ngươi vừa chiến đấu với Tàu Pảy Pảy không?\nTa tuy mù nhưng có thể đọc được ý nghĩ của ngươi\nNgươi chưa phải đối thủ của hắn đâu";
    public const string TASK_10_0 = "Tìm ta là đúng rồi đấy, để ta dạy ngươi vài chiêu, nhưng phải chăm chỉ mới học được đấy nhé\nNgươi sẵn luyện tập chưa";
    public const string TASK_10_2 = "Cảm ơn đã giúp đỡ chúng tôi. Xin hãy nhận viên ngọc rồng 6 sao này như món quà cảm ơn\nTừ giờ trở đi, khi nào cần thêm ngọc hãy đến tìm ta";
    public static readonly string[] TASK_11_0 =
    {
        "Ta thật sự hãnh diện về con. Giờ ta không còn gì để dạy cho con, nhưng có người còn giỏi hơn ta\nĐó là sư phụ ta Quy lão Kame, ngài rất thích đọc truyện Đôrêmon, con hãy đem tới ho ngài",
        "Ta thật sự hãnh diện về con. Giờ ta không còn gì để dạy cho con, nhưng có người còn giỏi hơn ta\nĐó là sư phụ ta Trưởng lão Guru, ngài rất thích đọc truyện Đôrêmon, con hãy đem tới ho ngài",
        "Ta thật sự hãnh diện về con. Giờ ta không còn gì để dạy cho con, nhưng có người còn giỏi hơn ta\nĐó là sư phụ ta Vua Vegeta, ngài rất thích đọc truyện Đôrêmon, con hãy đem tới ho ngài"
    };
    public static readonly string[] TASK_11_1 =
    {
        "Con là ai tìm ta có việc gì?\nThì ra con là %s cháu của ông Gôhan muốn ta dạy võ công cho con?\nMơ đi con\nTặng ta truyện Đôrêmon hả, thôi cũng được nhưng phải chịu khó nha\nĐây là chiêu thức độc quyền của ta, con cầm lấy cuốn bí kíp này mà học",
        "Con là ai tìm ta có việc gì?\nThì ra con là %s cháu của ông Moori muốn ta dạy võ công cho con?\nMơ đi con\nTặng ta truyện Đôrêmon hả, thôi cũng được nhưng phải chịu khó nha\nĐây là chiêu thức độc quyền của ta, con cầm lấy cuốn bí kíp này mà học",
        "Con là ai tìm ta có việc gì?\nThì ra con là %s cháu của ông Paragus muốn ta dạy võ công cho con?\nMơ đi con\nTặng ta truyện Đôrêmon hả, thôi cũng được nhưng phải chịu khó nha\nĐây là chiêu thức độc quyền của ta, con cầm lấy cuốn bí kíp này mà học"
    };
    public const string TASK_12_0 = "Giờ con hãy tham gia bang hội đi, có đồng đội học mau thành tài hơn";
    public const string TASK_12_FINISH = "Tốt lắm, bang của con đã đủ 5 thành viên, ta sẽ giao cho bang con một nhiệm vụ thử thách";
    public static readonly string[] TASK_13_0 =
    {
        "Con hãy cùng các thành viên trong bang tiêu diệt cho ta 30 con Heo rừng, 30 con Heo da xanh, 30 con heo Xayda\nTa sẽ có phần thưởng cho cả bang\nNhiệm vụ này rất khó khăn, ta cho con cuốn sách học chiêu Thái dương hạ san\nCon hãy chăm chỉ tập luyện, nó sẽ giúp sức cho con nhiều đấy",
        "Con hãy cùng các thành viên trong bang tiêu diệt cho ta 30 con Heo rừng, 30 con Heo da xanh, 30 con heo Xayda\nTa sẽ có phần thưởng cho cả bang\nNhiệm vụ này rất khó khăn, ta cho con cuốn sách học chiêu Trị thương\nCon hãy chăm chỉ tập luyện, nó sẽ giúp sức cho con nhiều đấy",
        "Con hãy cùng các thành viên trong bang tiêu diệt cho ta 30 con Heo rừng, 30 con Heo da xanh, 30 con heo Xayda\nTa sẽ có phần thưởng cho cả bang\nNhiệm vụ này rất khó khăn, ta cho con cuốn sách học chiêu Tái tạo Xayda\nCon hãy chăm chỉ tập luyện, nó sẽ giúp sức cho con nhiều đấy"
    };
    public const string TASK_13_FINISH = "Tốt lắm, vậy là ta đã có đủ lương thực cho các đệ tử rồi\nBang của con rất có tinh thần đồng đội, con hãy cùng các thành viên luyện tập chăm chỉ để thành tài nhé";
    public static readonly string[] TASK_14_0 =
    {
        "Trong lúc con đi làm nhiệm vụ, ta đã đọc hết cuốn Đôrêmon rồi, ta nghe nói bọn Ốc mượn hồn đang giữ tập 2, khi nào đủ mạnh con hãy đi tìm truyện về cho ta nhé",
        "Trong lúc con đi làm nhiệm vụ, ta đã đọc hết cuốn Đôrêmon rồi, ta nghe nói bọn Ốc sên đang giữ tập 2, khi nào đủ mạnh con hãy đi tìm truyện về cho ta nhé",
        "Trong lúc con đi làm nhiệm vụ, ta đã đọc hết cuốn Đôrêmon rồi, ta nghe nói bọn Heo Xayda mẹ đang giữ tập 2, khi nào đủ mạnh con hãy đi tìm truyện về cho ta nhé"
    };
    public static readonly string[] TASK_14_1 =
    {
        "Con Ốc mượn hồn này không giữ truyện, hãy tìm con Ôc mượn hồn khác",
        "Con Ốc sên này không giữ truyện, hãy tìm con Ôc sên khác",
        "Con Heo Xayda mẹ này không giữ truyện, hãy tìm con Heo Xayda mẹ khác"
    };
    public const string TASK_14_FINISH = "Con tìm thấy Đôrêmon tập 2 rồi à, tốt lắm, đưa cho ta nào";
    public const string TASK_15_0 = "Con tiến bộ rất nhanh, con đã là một chiến binh mạnh mẽ, tới lúc phải tiêu diệt kẻ thù để bảo vệ dân làng rồi\nỞ Đảo Bulông (Trái đất), bọn Bulon đã xuất hiện và tàn phá cư dân từ rất lâu, cho tới bây giờ vẫn chưa ai tiêu diệt được chúng\nĐồng bọn của chúng rải rác ở những hành tinh khác, khi nào sẵn sàng, con và đồng đội lên dường tiêu diệt lũ quái vật này nhé\nHoàn thành nhiệm vụ này, ta sẽ có phần thưởng cho con.";
    public const string TASK_15_FINISH = "Tốt lắm, ta sẽ giao cho con một nhiệm vụ thử thách";
    public const string TASK_16_0 = "Hãy đi tiêu diệt cho ta 20 con Tambourine tại Đông karin";
    public const string TASK_16_FINISH = "Chúc mừng con đã hoàn thành nhiệm vụ, hãy tiếp tục hành trình nào";
    public const string TASK_17_0 = "Hãy đến gặp Cui và giúp đỡ hắn ta";
    public const string TASK_17_FINISH = "Chúc mừng bạn đã hoàn thành nhiệm vụ, hãy tiếp tục";
    public const string TASK_18_0 = "Hãy đến gặp Cui và giúp đỡ hắn ta";
    public const string TASK_18_FINISH = "Chúc mừng bạn đã xử lý xong kuku, mập đầu đinh, rambo";
    public const string TASK_19_0 = "Hãy tiếp tục xử lý tiểu đội sát thủ";
    public const string TASK_19_FINISH = "Hãy tiếp tục xử lý tiểu đội sát thủ";
    public const string TASK_20_0 = "Hãy tiếp tục xử lý tiểu đội sát thủ";
    public const string TASK_20_FINISH = "Hãy tiếp tục xử lý tiểu đội sát thủ";
    public const string TASK_21_0 = "Hãy tiếp tục xử lý tiểu đội sát thủ";
    public const string TASK_21_FINISH = "Hãy tiếp tục xử lý tiểu đội sát thủ";
    public const string TASK_22_0 = "Hãy tiếp tục xử lý tiểu đội sát thủ";
    public const string TASK_22_FINISH = "Hãy tiếp tục xử lý tiểu đội sát thủ";
    public const string TASK_23_0 = "Hãy tiếp tục xử lý tiểu đội sát thủ";
    public const string TASK_23_FINISH = "Hãy tiếp tục xử lý tiểu đội sát thủ";
    public const string TASK_24_0 = "Nhiệm vụ tiếp theo sẽ được cập nhật sau";
}

/// <summary>Nghiệp vụ nhiệm vụ của người chơi.</summary>
public static class TaskService
{
    // Bảng npc mục tiêu dự phòng cho các nhiệm vụ đầu khi dữ liệu ma trận npcs chưa tách theo hành tinh.
    private static int[]? FallbackNpcs(int taskId, int gender)
    {
        int g = Math.Clamp(gender, 0, 2);
        return taskId switch
        {
            0 => new[] { -1, -1, new[] { 0, 2, 1 }[g], 3, 4, new[] { 0, 2, 1 }[g], -1 },
            1 => new[] { -1, new[] { 0, 2, 1 }[g] },
            2 => new[] { -1, new[] { 0, 2, 1 }[g] },
            3 => new[] { -1, -1, new[] { 0, 2, 1 }[g] },
            6 => new[] { -1, -1, -1, new[] { 0, 2, 1 }[g] },
            7 => new[] { -1, -1, new[] { 7, 8, 9 }[g], new[] { 0, 2, 1 }[g] },
            8 => new[] { -1, -1, new[] { 0, 2, 1 }[g], 17 },
            9 => new[] { 17, 17, -1, 18 },
            10 => new[] { 18, -1, 17, new[] { 0, 2, 1 }[g] },
            11 => new[] { -1, -1 },
            12 => new[] { -1, new[] { 13, 14, 15 }[g] },
            13 => new[] { -1, -1, -1, new[] { 13, 14, 15 }[g] },
            14 => new[] { -1, -1, new[] { 13, 14, 15 }[g] },
            _ => null
        };
    }

    // Fallback map cho server/database cũ chưa có cột maps tách theo hành tinh.
    // Các mã âm được đổi sang map thực ở TransformMapId, giống NROServerNodejs.
    private static int[]? FallbackMaps(int taskId, int gender)
    {
        int g = Math.Clamp(gender, 0, 2);
        return taskId switch
        {
            0 => new[] { -1, -2 },
            1 => new[] { -1, -2 },
            2 => new[] { -3, -2 },
            3 => new[] { -1, -4, -2 },
            4 => new[] { -5, -2 },
            5 => new[] { -1, -1, -1, -2 },
            6 => new[] { -6, -6 },
            7 => new[] { -7, -7, -6 },
            8 => new[] { -1, -8, -2 },
            9 => new[] { -9, -9 },
            10 => new[] { -1, -9, -9 },
            11 => new[] { -1, -1, -1, -9 },
            12 => new[] { -2, -2, -9 },
            13 => new[] { -1, -9 },
            14 => new[] { new[] { 27, -9 }, new[] { 31, -9 }, new[] { 35, -9 } }[g],
            15 => new[] { new[] { 30, -9 }, new[] { 34, -9 }, new[] { 38, -9 } }[g],
            16 => new[] { new[] { 6, -9 }, new[] { 10, -9 }, new[] { 19, -9 } }[g],
            _ => null
        };
    }

    public static TaskTemplate? GetTemplate(int id)
    {
        var templates = ServerData.Current?.TaskTemplates;
        if (templates is null)
        {
            return null;
        }
        for (int i = 0; i < templates.Count; i++)
        {
            if (templates[i].Id == id)
            {
                return templates[i];
            }
        }
        return null;
    }

    public static string GetName(TaskTemplate? template, int gender)
    {
        return TransformTaskText(template?.Name ?? string.Empty, gender);
    }

    private static string TransformTaskText(string text, int gender)
    {
        int g = Math.Clamp(gender, 0, 2);
        string Planet(string earth, string namek, string vegeta) => g switch
        {
            0 => earth,
            1 => namek,
            _ => vegeta
        };

        return (text ?? string.Empty)
            .Replace("%10", Planet("Quy Lão Kame", "Trưởng lão Guru", "Vua Vegeta"), StringComparison.Ordinal)
            .Replace("%11", Planet("Đảo Kamê", "Đảo Guru", "Vách núi đen"), StringComparison.Ordinal)
            .Replace("%12", Planet("ốc mượn hồn", "ốc sên", "heo Xayda mẹ"), StringComparison.Ordinal)
            .Replace("%1", Planet("Làng Aru", "Làng Mori", "Làng Kakarot"), StringComparison.Ordinal)
            .Replace("%2", Planet("Ông Gôhan", "Ông Moori", "Ông Paragus"), StringComparison.Ordinal)
            .Replace("%3", Planet("Đồi hoa cúc", "Đồi nấm tím", "Đồi hoang"), StringComparison.Ordinal)
            .Replace("%4", Planet("khủng long", "lợn lòi", "quỷ đất"), StringComparison.Ordinal)
            .Replace("%5", Planet("Vách núi Aru", "Vách núi Moori", "Vách núi Kakarot"), StringComparison.Ordinal)
            .Replace("%6", Planet("Thung lũng tre", "Thị trấn Moori", "Làng Plane"), StringComparison.Ordinal)
            .Replace("%7", Planet("Dr. Brief", "Cargo", "Cui"), StringComparison.Ordinal)
            .Replace("%8", Planet("Bunma", "Dende", "Appule"), StringComparison.Ordinal)
            .Replace("%9", Planet("thằn lằn bay", "phi long", "quỷ bay"), StringComparison.Ordinal);
    }

    /// <summary>Lấy chi tiết nhiệm vụ theo hành tinh (hỗ trợ cả chuỗi JSON mảng).</summary>
    public static string GetDetail(TaskTemplate? template, int gender)
    {
        if (template is null)
        {
            return string.Empty;
        }
        string detail = template.Detail ?? string.Empty;
        if (detail.StartsWith('['))
        {
            try
            {
                string[]? arr = JsonSerializer.Deserialize<string[]>(detail);
                if (arr is not null && arr.Length > 0)
                {
                    detail = arr[Math.Clamp(gender, 0, arr.Length - 1)] ?? string.Empty;
                }
            }
            catch (JsonException)
            {
                // Giữ nguyên nội dung gốc nếu không phải mảng JSON hợp lệ
            }
        }
        detail = TransformTaskText(detail, gender);
        if (template.RewardPower > 0)
        {
            detail += $"\nThưởng {Utils.Utils.FormatNumber(template.RewardPower)} sức mạnh";
        }
        if (template.RewardPotential > 0)
        {
            detail += $"\nThưởng {Utils.Utils.FormatNumber(template.RewardPotential)} tiềm năng";
        }
        if (template.RewardGold > 0)
        {
            detail += $"\nThưởng {Utils.Utils.FormatNumber(template.RewardGold)} vàng";
        }
        if (template.RewardGem > 0)
        {
            detail += $"\nThưởng {Utils.Utils.FormatNumber(template.RewardGem)} ngọc";
        }
        if (template.RewardGemLock > 0)
        {
            detail += $"\nThưởng {Utils.Utils.FormatNumber(template.RewardGemLock)} hồng ngọc";
        }
        return detail;
    }

    public static string[] GetSubNames(TaskTemplate? template, int gender)
    {
        if (template is null)
        {
            return Array.Empty<string>();
        }
        string[] source = template.SubNames ?? Array.Empty<string>();
        string[] result = new string[source.Length];
        for (int i = 0; i < source.Length; i++)
        {
            result[i] = TransformTaskText(source[i] ?? string.Empty, gender);
        }
        return result;
    }

    public static int[] GetNpcs(TaskTemplate? template, int gender)
    {
        if (template is null)
        {
            return Array.Empty<int>();
        }
        int[][] npcs = template.Npcs ?? Array.Empty<int[]>();
        int[] selected;
        if (npcs.Length == 0)
        {
            selected = FallbackNpcs(template.Id, gender) ?? Array.Empty<int>();
        }
        else if (gender >= 0 && gender < npcs.Length && npcs[gender].Length > 0)
        {
            selected = npcs[gender];
        }
        else if (npcs.Length == 1)
        {
            selected = npcs[0];
        }
        else
        {
            return Array.Empty<int>();
        }

        return selected.Select(id => TransformNpcId(id, gender)).ToArray();
    }

    public static int[] GetMaps(TaskTemplate? template, int gender)
    {
        if (template is null)
        {
            return Array.Empty<int>();
        }
        int[][] maps = template.Maps ?? Array.Empty<int[]>();
        int[] selected;
        if (maps.Length == 0)
        {
            selected = FallbackMaps(template.Id, gender) ?? Array.Empty<int>();
        }
        else if (gender >= 0 && gender < maps.Length && maps[gender].Length > 0)
        {
            selected = maps[gender];
        }
        else if (maps.Length == 1)
        {
            selected = maps[0];
        }
        else
        {
            selected = FallbackMaps(template.Id, gender) ?? Array.Empty<int>();
        }

        if (selected.Length == 0)
        {
            selected = FallbackMaps(template.Id, gender) ?? Array.Empty<int>();
        }

        return selected.Select(id => TransformMapId(id, gender)).ToArray();
    }

    // Đồng bộ quy ước map đặc biệt của NROServerNodejs trước khi gửi task cho client.
    private static int TransformMapId(int id, int gender)
    {
        int g = Math.Clamp(gender, 0, 2);
        return id switch
        {
            -2 => new[] { MapNames.NHA_GOHAN, MapNames.NHA_MOORI, MapNames.NHA_BROLY }[g],
            -3 => new[] { 1, 8, 15 }[g],
            -4 => new[] { 39, 40, 41 }[g],
            -5 => new[] { 2, 9, 16 }[g],
            -6 => new[] { 24, 25, 26 }[g],
            -7 => new[] { 3, 11, 17 }[g],
            -8 => new[] { MapNames.LANG_ARU, MapNames.LANG_MORI, MapNames.LANG_KAKAROT }[g],
            -9 => new[] { 5, 13, 20 }[g],
            _ => id
        };
    }

    // Đồng bộ mã NPC theo hành tinh; -1 là bước không yêu cầu nói chuyện NPC.
    private static int TransformNpcId(int id, int gender)
    {
        int g = Math.Clamp(gender, 0, 2);
        return id switch
        {
            -2 => new[] { NpcNames.ONG_GOHAN, NpcNames.ONG_MOORI, NpcNames.ONG_PARAGUS }[g],
            -3 => new[] { NpcNames.DR_BRIEF, NpcNames.CARGO, NpcNames.CUI }[g],
            -4 => new[] { NpcNames.BUNMA, NpcNames.DENDE, NpcNames.APPULE }[g],
            -5 => new[] { NpcNames.QUY_LAO_KAME, NpcNames.TRUONG_LAO_GURU, NpcNames.VUA_VEGETA }[g],
            _ => id
        };
    }

    public static string[] GetContents(TaskTemplate? template, int gender)
    {
        if (template is null)
        {
            return Array.Empty<string>();
        }
        string[][] contents = template.Contents ?? Array.Empty<string[]>();
        if (contents.Length == 0)
        {
            return Array.Empty<string>();
        }
        string[] selected;
        if (gender >= 0 && gender < contents.Length && contents[gender].Length > 0)
        {
            selected = contents[gender];
        }
        else if (contents.Length == 1)
        {
            selected = contents[0];
        }
        else
        {
            return Array.Empty<string>();
        }

        string[] result = new string[selected.Length];
        for (int i = 0; i < selected.Length; i++)
        {
            result[i] = TransformTaskText(selected[i] ?? string.Empty, gender);
        }
        return result;
    }

    public static int[] GetCounts(TaskTemplate? template, int gender)
    {
        return template?.Counts ?? Array.Empty<int>();
    }

    /// <summary>Kiểm tra npc hiện tại có phải mục tiêu của bước nhiệm vụ đang làm hay không.</summary>
    public static bool IsTaskNpc(Player player, int npcId)
    {
        TaskState task = player.TaskMain ?? new TaskState();
        TaskTemplate? template = GetTemplate(task.Id);
        int[] npcs = GetNpcs(template, player.Gender);
        if (task.Index >= 0 && task.Index < npcs.Length)
        {
            return npcs[task.Index] == npcId;
        }
        return false;
    }

    private static int NowStamp()
    {
        return (int)Math.Min(int.MaxValue, JavaTime.CurrentTimeMillis() / 1000);
    }

    /// <summary>Chuyển sang bước kế tiếp của nhiệm vụ hiện tại.</summary>
    public static void TaskNext(Player player)
    {
        var task = player.TaskMain ??= new TaskState();
        task.Index++;
        task.Count = 0;
        player.Service.TaskNext();
        task.LastTask = NowStamp();
    }

    /// <summary>Chuyển sang nhiệm vụ mới, trao thưởng nhiệm vụ cũ và đồng bộ dữ liệu.</summary>
    public static void UpdateTask(Player player, int taskId)
    {
        var oldTask = player.TaskMain;
        if (oldTask is not null)
        {
            TaskTemplate? oldTemplate = GetTemplate(oldTask.Id);
            if (oldTemplate is not null)
            {
                if (oldTemplate.RewardPower > 0)
                {
                    player.Info.Power += oldTemplate.RewardPower;
                    BoMongService.CheckDatSm(player, 0);
                    player.Service.SendThongBao($"Bạn được thưởng {oldTemplate.RewardPower} sức mạnh");
                }
                if (oldTemplate.RewardPotential > 0)
                {
                    player.Info.Potential += oldTemplate.RewardPotential;
                }
                if (oldTemplate.RewardGold > 0)
                {
                    player.AddGold(oldTemplate.RewardGold);
                }
                if (oldTemplate.RewardGem > 0)
                {
                    player.AddDiamond(oldTemplate.RewardGem);
                }
                if (oldTemplate.RewardGemLock > 0)
                {
                    player.AddDiamondLock(oldTemplate.RewardGemLock);
                }
            }
        }
        player.TaskMain = new TaskState { Id = taskId, Count = 0, Index = 0, LastTask = NowStamp() };
        player.Service.SendTask();
        player.Service.LoadPoint();
        BoMongService.OnTaskAssigned(player);
        player.SaveData();
    }

    /// <summary>Cộng tiến độ nhiệm vụ hiện tại và tự chuyển bước khi đạt yêu cầu.</summary>
    public static void UpdateTaskCount(Player player, int add)
    {
        var task = player.TaskMain ??= new TaskState();
        task.Count += add;
        if (task.Id == 1)
        {
            player.Service.SendThongBao($"Bạn đánh được {task.Count}/5 mộc nhân");
        }
        else if (task.Id == 2)
        {
            player.Service.SendThongBao($"Bạn nhặt được {task.Count}/10 Đùi gà");
        }
        player.Service.UpdateTaskCount();
        TaskTemplate? template = GetTemplate(task.Id);
        int[] counts = GetCounts(template, player.Gender);
        int countMax = task.Index >= 0 && task.Index < counts.Length ? counts[task.Index] : -1;
        if (countMax > 0)
        {
            if (task.Count >= countMax)
            {
                TaskNext(player);
            }
        }
        else
        {
            TaskNext(player);
        }
        task.LastTask = NowStamp();
        player.SaveData();
    }

    private static Item CreateItem(int id)
    {
        var item = new Item((short)id);
        item.SetDefaultOptions();
        item.Quantity = 1;
        return item;
    }

    private static string TextAt(string[] values, int gender)
    {
        if (values.Length == 0)
        {
            return string.Empty;
        }
        return values[Math.Clamp(gender, 0, values.Length - 1)];
    }

    /// <summary>Hội thoại với npc mục tiêu của nhiệm vụ hiện tại.</summary>
    public static bool TaskTalk(Player player, NpcPlacement npc)
    {
        if (npc is null)
        {
            return false;
        }
        var task = player.TaskMain;
        if (task is null)
        {
            return false;
        }
        int id = task.Id;
        int index = task.Index;
        int gender = Math.Clamp((int)player.Gender, 0, 2);
        short npcTemplateId = npc.TemplateId;
        short avatar = npc.Avatar;
        Service service = player.Service;

        if (id == 0)
        {
            if (index == 2)
            {
                service.SendOpenUISay(npcTemplateId, TaskText.TASK_0_2, avatar);
                TaskNext(player);
                return true;
            }
            if (index == 5)
            {
                service.SendOpenUISay(npcTemplateId, TaskText.TASK_0_5, avatar);
                TaskNext(player);
                int skillId = player.Gender == 1 ? 2 : player.Gender == 2 ? 4 : 0;
                Skill? skill = ItemUseService.FindPlayerSkill(player, skillId, 1);
                if (skill is not null)
                {
                    player.Skills.Add(skill.Clone());
                    service.LoadSkill();
                    player.Shortcut[0] = skillId;
                    var shortcutData = new byte[player.Shortcut.Length];
                    for (int i = 0; i < player.Shortcut.Length; i++)
                    {
                        shortcutData[i] = (byte)player.Shortcut[i];
                    }
                    service.ChangeOnSkill(shortcutData);
                }
                UpdateTask(player, 1);
                return true;
            }
        }
        else if (id == 1 && index == 1)
        {
            service.SendOpenUISay(npcTemplateId, TextAt(TaskText.TASK_1_1, gender), avatar);
            UpdateTask(player, 2);
            return true;
        }
        else if (id == 2 && index == 1)
        {
            int bagIndex = player.GetIndexBagById(73);
            if (bagIndex != -1)
            {
                Item? drumstick = player.GetItemInBag(73);
                player.RemoveItem(bagIndex, drumstick?.Quantity ?? 1);
            }
            string text = TaskText.TASK_2_1 + "\n" + TextAt(TaskText.TASK_3_0, gender);
            service.SendOpenUISay(npcTemplateId, text, avatar);
            UpdateTask(player, 3);
            return true;
        }
        else if (id == 3 && index == 2)
        {
            service.SendOpenUISay(npcTemplateId, TaskText.TASK_3_FINISH, avatar);
            UpdateTask(player, 6);
            player.UpdateSkin();
            service.SendUpdateBagOf(player);
            player.RefreshEquip(false, false);
            return true;
        }
        else if (id == 4 && index == 1)
        {
            string text = TaskText.TASK_4_FINISH + "\n" + TaskText.TASK_6_0;
            service.SendOpenUISay(npcTemplateId, text, avatar);
            UpdateTask(player, 6);
            return true;
        }
        else if (id == 6 && index == 3)
        {
            string text = TaskText.TASK_6_FINISH + "\n" + TaskText.TASK_7_0;
            service.SendOpenUISay(npcTemplateId, text, avatar);
            int itemId = gender == 1 ? 80 : gender == 2 ? 88 : 67;
            player.AddItem(CreateItem(itemId));
            UpdateTask(player, 7);
            return true;
        }
        else if (id == 7)
        {
            if (index == 2)
            {
                service.SendOpenUISay(npcTemplateId, TaskText.TASK_7_2, avatar);
                TaskNext(player);
                return true;
            }
            if (index == 3)
            {
                string text = TaskText.TASK_7_3 + "\n" + TextAt(TaskText.TASK_8_0, gender);
                service.SendOpenUISay(npcTemplateId, text, avatar);
                UpdateTask(player, 8);
                return true;
            }
        }
        else if (id == 8)
        {
            if (index == 2)
            {
                service.SendOpenUISay(npcTemplateId, TaskText.TASK_7_2, avatar);
                TaskNext(player);
                return true;
            }
            if (index == 3)
            {
                string text = TaskText.TASK_7_3 + "\n" + TextAt(TaskText.TASK_8_0, gender);
                service.SendOpenUISay(npcTemplateId, text, avatar);
                UpdateTask(player, 9);
                return true;
            }
        }
        else if (id == 9)
        {
            if (index == 0)
            {
                service.SendOpenUISay(npcTemplateId, TaskText.TASK_9_0, avatar);
                TaskNext(player);
                return true;
            }
            if (index == 1)
            {
                service.SendOpenUISay(npcTemplateId, TaskText.TASK_9_1, avatar);
                TaskNext(player);
                BossManager.AppearTaoPaiPai(player);
                return true;
            }
            if (index == 3)
            {
                string text = TaskText.TASK_9_3 + "\n" + TaskText.TASK_10_0;
                service.SendOpenUISay(npcTemplateId, text, avatar);
                UpdateTask(player, 10);
                return true;
            }
        }
        else if (id == 10)
        {
            if (index == 2)
            {
                service.SendOpenUISay(npcTemplateId, TaskText.TASK_10_2, avatar);
                player.AddItem(CreateItem(19));
                TaskNext(player);
                return true;
            }
            if (index == 3)
            {
                UpdateTask(player, 11);
                service.SendOpenUISay(npcTemplateId, TextAt(TaskText.TASK_11_0, gender), avatar);
                player.AddItem(CreateItem(85));
                return true;
            }
        }
        else if (id == 11)
        {
            if (index == 1)
            {
                int bagIndex = player.GetIndexBagById(85);
                if (bagIndex != -1)
                {
                    Item? book = player.GetItemInBag(85);
                    player.RemoveItem(bagIndex, book?.Quantity ?? 1);
                }
                string text = string.Format(TextAt(TaskText.TASK_11_1, gender), player.Name) + "\n" + TaskText.TASK_12_0;
                service.SendOpenUISay(npcTemplateId, text, avatar);
                int itemId = gender == 1 ? 101 : gender == 2 ? 108 : 94;
                player.AddItem(CreateItem(itemId));
                UpdateTask(player, 12);
                return true;
            }
        }
        else if (id == 12)
        {
            if (index == 1)
            {
                bool inClan = player.ClanId >= 0 || player.ClanRef is not null;
                if (inClan)
                {
                    string text = TaskText.TASK_12_FINISH + "\n" + TextAt(TaskText.TASK_13_0, gender);
                    service.SendOpenUISay(npcTemplateId, text, avatar);
                    int itemId = gender == 1 ? 122 : gender == 2 ? 129 : 115;
                    player.AddItem(CreateItem(itemId));
                    UpdateTask(player, 13);
                    return true;
                }
                service.SendOpenUISay(npcTemplateId, "Con hãy vào bang hội có 5 thành viên trở lên để cùng chiến đấu", avatar);
            }
        }
        else if (id == 13)
        {
            if (index == 3)
            {
                string text = TaskText.TASK_13_FINISH + "\n" + TextAt(TaskText.TASK_14_0, gender);
                service.SendOpenUISay(npcTemplateId, text, avatar);
                UpdateTask(player, 14);
                return true;
            }
        }
        else if (id == 14)
        {
            if (index == 2)
            {
                string text = TaskText.TASK_14_FINISH + "\n" + TaskText.TASK_15_0;
                service.SendOpenUISay(npcTemplateId, text, avatar);
                UpdateTask(player, 15);
                return true;
            }
        }
        else if (id == 15)
        {
            if (index == 4)
            {
                string text = TaskText.TASK_15_FINISH + "\n" + TaskText.TASK_16_0;
                service.SendOpenUISay(npcTemplateId, text, avatar);
                UpdateTask(player, 16);
                return true;
            }
        }
        else if (id == 16)
        {
            if (index == 3)
            {
                string text = TaskText.TASK_16_FINISH + "\n" + TaskText.TASK_17_0;
                service.SendOpenUISay(npcTemplateId, text, avatar);
                UpdateTask(player, 17);
                return true;
            }
        }
        if (id == 18)
        {
            if (index == 5)
            {
                string text = TaskText.TASK_18_FINISH + "\n" + TaskText.TASK_19_0;
                service.SendOpenUISay(npcTemplateId, text, avatar);
                UpdateTask(player, 19);
                return true;
            }
        }
        else if (id == 19)
        {
            if (index == 3)
            {
                string text = TaskText.TASK_19_FINISH + "\n" + TaskText.TASK_20_0;
                service.SendOpenUISay(npcTemplateId, text, avatar);
                UpdateTask(player, 20);
                return true;
            }
        }
        else if (id == 20)
        {
            if (index == 6)
            {
                string text = TaskText.TASK_20_FINISH + "\n" + TaskText.TASK_21_0;
                service.SendOpenUISay(npcTemplateId, text, avatar);
                UpdateTask(player, 21);
                return true;
            }
        }
        else if (id == 21)
        {
            if (index == 4)
            {
                string text = TaskText.TASK_21_FINISH + "\n" + TaskText.TASK_22_0;
                service.SendOpenUISay(npcTemplateId, text, avatar);
                UpdateTask(player, 22);
                return true;
            }
        }
        else if (id == 22)
        {
            if (index == 0)
            {
                service.SendOpenUISay(npcTemplateId, "Cảm ơn bạn đã đến đây hỗ trợ, hãy đến điểm hẹn để gặp bọn Robot sát thủ nào", avatar);
                TaskNext(player);
                return true;
            }
            if (index == 5)
            {
                string text = TaskText.TASK_22_FINISH + "\n" + TaskText.TASK_23_0;
                service.SendOpenUISay(npcTemplateId, text, avatar);
                UpdateTask(player, 23);
                return true;
            }
        }
        else if (id == 23)
        {
            if (index == 4)
            {
                string text = TaskText.TASK_23_FINISH + "\n" + TaskText.TASK_24_0;
                service.SendOpenUISay(npcTemplateId, text, avatar);
                UpdateTask(player, 24);
                return true;
            }
        }
        else if (id == 24)
        {
            if (index == 5)
            {
                string text = TaskText.TASK_23_FINISH + "\n" + TaskText.TASK_24_0;
                service.SendOpenUISay(npcTemplateId, text, avatar);
                UpdateTask(player, 25);
                return true;
            }
        }
        else if (id == 25)
        {
            if (index == 5)
            {
                string text = TaskText.TASK_23_FINISH + "\n" + TaskText.TASK_24_0;
                service.SendOpenUISay(npcTemplateId, text, avatar);
                UpdateTask(player, 26);
                return true;
            }
        }
        else if (id == 26)
        {
            if (index == 4)
            {
                string text = TaskText.TASK_23_FINISH + "\n" + TaskText.TASK_24_0;
                service.SendOpenUISay(npcTemplateId, text, avatar);
                UpdateTask(player, 27);
                return true;
            }
        }
        else if (id == 27)
        {
            if (index == 0)
            {
                TaskNext(player);
                return true;
            }
            if (index == 5)
            {
                UpdateTask(player, 28);
                return true;
            }
        }
        else if (id == 28)
        {
            if (index == 5)
            {
                UpdateTask(player, 29);
                return true;
            }
        }
        return false;
    }
}
