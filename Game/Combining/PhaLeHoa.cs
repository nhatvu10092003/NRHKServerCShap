// ============================================================================
// Tệp: PhaLeHoa.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ pha lê hóa trang bị (nâng sao pha lê tối đa 8 sao) bằng vàng.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ pha lê hóa trang bị bằng vàng.</summary>
public sealed class PhaLeHoa : Combine
{
    public static readonly long[] Fee = { 10_000_000, 20_000_000, 40_000_000, 80_000_000, 140_000_000, 220_000_000, 320_000_000, 500_000_000 };
    public static readonly double[] Percent = { 80, 60, 20, 10, 3, 2, 1, 0.5 };
    public static readonly double[] PercentReal = { 80, 60, 20, 3, 2, 0.3, 0.05, 0.025 };
    public const byte MaxStar = 8;

    public PhaLeHoa(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn trang bị\n"
            + "(Áo, quần, găng, giày hoặc rada)\n"
            + "Sau đó chọn 'Nâng cấp'";
        Info2 = "Ta sẽ phù phép\n"
            + "cho trang bị của ngươi\n"
            + "trở thành trang bị pha lê";
    }

    private static bool IsValidEquipment(Item? item)
        => item is not null && (item.Template.Type < 5 || item.Template.Type == 32);

    public override void Confirm()
    {
        Item? item = ItemCombine.Count == 1 ? GetSelectedItem(ItemCombine[0]) : null;
        if (!IsValidEquipment(item) || item is null)
        {
            Player.Service.DialogMessage("Trang bị không phù hợp");
            return;
        }
        int sao = 0;
        string detail = "|0|";
        int size = item.ItemOptions.Count;
        for (int i = 0; i < size; i++)
        {
            ItemOption option = item.ItemOptions[i];
            if (option.Id == 102)
            {
                continue;
            }
            if (option.Id == 107)
            {
                sao = option.Param;
            }
            else
            {
                detail += OptionString(option) + "\n";
            }
        }
        if (sao >= MaxStar)
        {
            Player.Service.DialogMessage("Số lượng sao pha lê đã đạt tối đa");
            return;
        }
        var option2 = new ItemOption(107, sao + 1);
        detail += OptionString(option2);
        string name = item.Template.Name;
        string percent = "|2|" + "Tỉ lệ thành công: " + PercentText(Percent[sao]) + "%";
        string require1 = "Cần " + Utils.Utils.CurrencyFormat(Fee[sao]) + " vàng";
        bool error = false;
        if (Player.Gold < Fee[sao])
        {
            require1 = "|7|" + require1;
            error = true;
        }
        else
        {
            require1 = "|2|" + require1;
        }
        string info = name + "\n" + detail + "\n" + percent + "\n" + require1;
        Player.Menus.Clear();
        if (!error)
        {
            if (Player.Gold >= Fee[sao])
            {
                AddMenu(CommandMenu.COMBINE, "Nâng cấp\n1 lần", 1);
            }
            else
            {
                Player.Service.SendThongBao("Bạn không có đủ vàng");
                return;
            }
            if (Player.Gold >= Fee[sao] * 10L)
            {
                AddMenu(CommandMenu.COMBINE, "Nâng cấp\n10 lần", 10);
            }
            if (Player.Gold >= Fee[sao] * 100L)
            {
                AddMenu(CommandMenu.COMBINE, "Nâng cấp\n100 lần", 100);
            }
        }
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm(info);
    }

    public override void DoCombine()
    {
        Item? item = ItemCombine.Count == 1 ? GetSelectedItem(ItemCombine[0]) : null;
        if (!IsValidEquipment(item) || item is null)
        {
            Player.Service.DialogMessage("Trang bị không phù hợp");
            return;
        }
        ItemOption? option2 = null;
        int size = item.ItemOptions.Count;
        for (int i = 0; i < size; i++)
        {
            ItemOption option = item.ItemOptions[i];
            if (option.Id == 107)
            {
                option2 = option;
                break;
            }
        }
        if (option2 is null)
        {
            option2 = new ItemOption(107, 0);
        }
        int sao = option2.Param;
        if (sao >= MaxStar)
        {
            Player.Service.SendThongBao("Số lượng sao pha lê đã đạt tối đa");
            return;
        }
        int total = Count;
        if (Player.Gold < (long)total * Fee[sao])
        {
            Player.Service.SendThongBao("Bạn không đủ vàng");
            return;
        }
        bool isUpgrade = false;
        long gold = 0;
        int percent = (int)(PercentReal[sao] * 100);
        int remaining = total;
        while (!isUpgrade && remaining > 0 && gold + Fee[sao] <= Player.Gold)
        {
            remaining--;
            gold += Fee[sao];
            isUpgrade = Utils.Utils.NextInt(10000) < percent;
        }
        Player.AddGold(-gold);
        if (isUpgrade)
        {
            if (option2.Param == 0)
            {
                AddOption(item, option2);
            }
            option2.Param++;
            Player.Service.RefreshItem(1, item);
            Result(2);
            if (total > 1)
            {
                int countUse = total - remaining;
                Utils.Utils.SetTimeout(() => Player.Service.ServerMessage2($"Bạn đã đập {countUse} lần"), 1000);
            }
        }
        else
        {
            Result(3);
        }
    }
}
