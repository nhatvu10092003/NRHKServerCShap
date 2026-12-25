// ============================================================================
// Tệp: DoiDoKichHoat.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ đổi trang bị Hủy Diệt thành trang bị Kích Hoạt ngẫu nhiên cấp 1-12 và chỉ số.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Server;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ đổi đồ Kích Hoạt.</summary>
public sealed class DoiDoKichHoat : Combine
{
    public static readonly int[] Skhtd = { 40, 40, 20 };
    public static readonly int[] Skhnm = { 20, 20, 60 };
    public static readonly int[] Skhxd = { 20, 60, 20 };
    private const long GoldRequire = 500_000_000;
    private const int MinLevel = 1;

    private static readonly int[] LevelWeights = { 150, 150, 150, 120, 120, 100, 80, 60, 40, 20, 5, 5 };

    public static readonly int[][][] Options =
    {
        new[] { new[] { 127, 139 }, new[] { 128, 140 }, new[] { 129, 141 } },
        new[] { new[] { 130, 142 }, new[] { 131, 143 }, new[] { 132, 144 } },
        new[] { new[] { 133, 136 }, new[] { 134, 137 }, new[] { 135, 138 } }
    };

    public DoiDoKichHoat(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn 1 món đồ Hủy Diệt\n"
            + "Sau đó chọn 'Nâng Cấp'";
        Info2 = "Ta sẽ phù phép\n"
            + "Biến đồ Hủy Diệt thành Đồ Kích hoạt\n"
            + "Giữ nguyên loại trang bị\n"
            + "Ngẫu nhiên Level 1 - 12 và Option";
    }

    private static int GetRandomLevel()
    {
        int totalWeight = 0;
        foreach (int weight in LevelWeights)
        {
            totalWeight += weight;
        }
        int randomValue = Utils.Utils.NextInt(totalWeight);
        int currentSum = 0;
        for (int i = 0; i < LevelWeights.Length; i++)
        {
            currentSum += LevelWeights[i];
            if (randomValue < currentSum)
            {
                return i + MinLevel;
            }
        }
        return MinLevel;
    }

    private static short GetRandomItemTemplateId(int type, int gender, int level)
    {
        ServerData? data = ServerData.Current;
        if (data is null)
        {
            return -1;
        }
        var matchingIds = new List<int>();
        foreach (ItemTemplate template in data.ItemTemplates.Values)
        {
            if (template.Id == 693 || template.Id == 691 || template.Id == 692)
            {
                continue;
            }
            if (template.Type == type && template.Level == level)
            {
                if (type == 4)
                {
                    if (template.Gender == 3 || template.Gender == gender)
                    {
                        matchingIds.Add(template.Id);
                    }
                }
                else if (template.Gender == gender)
                {
                    matchingIds.Add(template.Id);
                }
            }
        }
        if (matchingIds.Count == 0)
        {
            return -1;
        }
        return (short)matchingIds[Utils.Utils.NextInt(matchingIds.Count)];
    }

    private static int GetRandomIndexByPercentage(int gender)
    {
        int[] percentages;
        switch (gender)
        {
            case 0:
                percentages = Skhtd;
                break;
            case 1:
                percentages = Skhnm;
                break;
            case 2:
                percentages = Skhxd;
                break;
            default:
                percentages = Skhtd;
                break;
        }
        int totalPercentage = 0;
        foreach (int percentage in percentages)
        {
            totalPercentage += percentage;
        }
        int randomValue = Utils.Utils.NextInt(totalPercentage);
        int currentSum = 0;
        for (int i = 0; i < percentages.Length; i++)
        {
            currentSum += percentages[i];
            if (randomValue < currentSum)
            {
                return i;
            }
        }
        return 0;
    }

    public override void Confirm()
    {
        if (ItemCombine.Count != 1)
        {
            Player.Service.DialogMessage("Số lượng trang bị không hợp lệ");
            return;
        }
        Item? item = GetSelectedItem(ItemCombine[0]);
        if (item is null || item.Template.Type >= 5 || item.Template.Level != 14)
        {
            Player.Service.DialogMessage("Vật phẩm không hợp lệ");
            return;
        }
        string info = "Sau khi nâng cấp, sẽ nhận được 1 trang bị Kích Hoạt cùng loại (giữ nguyên loại trang bị, ngẫu nhiên Level 1 - 12 và Option, cần 500tr vàng)";
        Player.Menus.Clear();
        AddMenu(CommandMenu.COMBINE, "Đồng ý\n500tr vàng", -1);
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm(info);
    }

    public override void DoCombine()
    {
        if (ItemCombine.Count != 1)
        {
            Player.Service.DialogMessage("Số lượng trang bị không hợp lệ");
            return;
        }
        Item? oldItem = GetSelectedItem(ItemCombine[0]);
        if (oldItem is null || oldItem.Template.Type >= 5 || oldItem.Template.Level != 14)
        {
            Player.Service.DialogMessage("Vật phẩm không hợp lệ");
            return;
        }
        if (Player.Gold < GoldRequire)
        {
            Player.Service.SendThongBao("Bạn không đủ vàng");
            return;
        }
        int gender = oldItem.Template.Gender;
        if (oldItem.Template.Type == 4 && gender == 3)
        {
            gender = Utils.Utils.NextInt(3);
        }
        int itemType = oldItem.Template.Type;
        int randomLevel = GetRandomLevel();
        short templateId = GetRandomItemTemplateId(itemType, gender, randomLevel);
        if (templateId == -1)
        {
            Player.Service.DialogMessage("Không tìm thấy trang bị phù hợp. Vui lòng thử lại.");
            return;
        }
        Player.AddGold(-GoldRequire);
        short oldIcon = oldItem.Template.IconId;
        Result(2, oldIcon, oldIcon);
        var newItem = new Item(templateId) { Quantity = 1 };
        newItem.SetDefaultOptions();
        int index = GetRandomIndexByPercentage(gender);
        int[][] genderOptions = Options[Math.Clamp(gender, 0, 2)];
        AddOption(newItem, new ItemOption(genderOptions[index][0], 0));
        AddOption(newItem, new ItemOption(genderOptions[index][1], 0));
        AddOption(newItem, new ItemOption(30, 0));
        newItem.IndexUI = ItemCombine[0];
        Player.ItemBag[newItem.IndexUI] = newItem;
        Player.Service.RefreshItem(1, newItem);
        Update();
    }
}
