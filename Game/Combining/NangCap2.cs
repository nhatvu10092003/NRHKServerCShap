// ============================================================================
// Tệp: NangCap2.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ nâng cấp trang bị từ +6 lên +10 bằng đá nâng cấp cấp cao và đá bảo vệ.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ nâng cấp trang bị cấp cao (từ +6 đến +10).</summary>
public sealed class NangCap2 : Combine
{
    public static readonly double[] Percent = { 1, 0.5, 0.3, 0.1 };
    public static readonly int[] PercentReal = { 2000, 10000, 20000, 40000 };
    public const byte MaxUpgrade = 10;
    private const long GoldRequire = 100_000_000;
    private const int ProtectStoneId = 987;

    public NangCap2(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn trang bị\n"
            + "(Áo,quần,găng,giày hoặc rada)\n"
            + "Chọn đá nâng cấp\n"
            + "Chọn đá bảo vệ\n"
            + "Sau đó chọn 'Nâng cấp'";
        Info2 = "Ta sẽ phù phép\n"
            + "cho trang bị của ngươi\n"
            + "trở nên mạnh mẽ";
    }

    private static int GetBonus(Item? item)
    {
        if (item is null || item.Template.Type != 20)
        {
            return 0;
        }
        switch (item.Template.Id)
        {
            case 2199: return 5;
            case 2200: return 10;
            case 2201: return 20;
            case 2202: return 40;
            case 2203: return 80;
            case 2204: return 160;
            case 2205: return 350;
            default: return 0;
        }
    }

    private static int BaseOptionIdForType(int type)
    {
        switch (type)
        {
            case 0: return 47;
            case 1: return 6;
            case 2: return 0;
            case 3: return 7;
            case 4: return 14;
            default: return -1;
        }
    }

    private bool CollectItems(out Item? equip, out Item? stone, out Item? protect)
    {
        equip = null;
        stone = null;
        protect = null;
        foreach (Item item in GetSelectedItems())
        {
            int type = item.Template.Type;
            if (type < 5)
            {
                equip = item;
            }
            else if (type == 20)
            {
                stone = item;
            }
            else if (item.Template.Id == ProtectStoneId)
            {
                protect = item;
            }
        }
        if (equip is null || stone is null || protect is null)
        {
            Player.Service.DialogMessage("Cần 1 trang bị, đá nâng cấp và đá bảo vệ");
            return false;
        }
        return true;
    }

    private static int GetUpgrade(Item equip, out ItemOption? itemOption)
    {
        itemOption = null;
        int baseOptionId = BaseOptionIdForType(equip.Template.Type);
        int upgrade = 0;
        foreach (ItemOption option in equip.ItemOptions)
        {
            if (itemOption is null && option.Id == baseOptionId)
            {
                itemOption = option;
            }
            if (option.Id == 72)
            {
                upgrade = option.Param;
            }
        }
        return upgrade;
    }

    public override void Confirm()
    {
        if (ItemCombine.Count > 3)
        {
            Player.Service.DialogMessage("Cần 1 trang bị, đá nâng cấp và đá bảo vệ");
            return;
        }
        if (!CollectItems(out Item? equip, out Item? stone, out Item? protect) || equip is null || stone is null)
        {
            return;
        }
        _ = protect;
        int upgrade = GetUpgrade(equip, out ItemOption? itemOption);
        if (itemOption is null)
        {
            Player.Service.DialogMessage("Cần 1 trang bị, đá nâng cấp và đá bảo vệ");
            return;
        }
        if (upgrade < 6)
        {
            Player.Service.DialogMessage("Chỉ có thể nâng cấp trang bị từ cấp 6 trở lên");
            return;
        }
        if (upgrade >= MaxUpgrade)
        {
            Player.Service.DialogMessage("Trang bị đã đạt cấp tối đa");
            return;
        }
        int bonus = GetBonus(stone);
        if (bonus == 0)
        {
            return;
        }
        int param = itemOption.Param;
        int add = param * 10 / 100;
        if (add == 0)
        {
            add = 1;
        }
        var itemOption2 = new ItemOption(itemOption.Id, param + add);
        long gold = GoldRequire;
        int da = 1;
        string name = "|2|" + equip.Template.Name + " (+" + upgrade + ")";
        string before = "|0|" + OptionString(itemOption);
        string upgrade2 = "|2|Sau khi nâng cấp (+" + (upgrade + 1) + ")";
        string after = "|1|" + OptionString(itemOption2);
        string percent = "|2|Tỉ lệ thành công: " + PercentText(Percent[upgrade - 6]) + "%";
        string require1 = "Cần " + da + " " + stone.Template.Name;
        string require2 = "Cần " + Utils.Utils.CurrencyFormat(gold) + " vàng";
        string bonusStr = $"Dùng {stone.Template.Name} sẽ tăng {bonus} điểm may mắn , giúp tăng khả năng nâng cấp thành công";
        bool error = false;
        if (stone.Quantity < da)
        {
            require1 = "|7|" + require1;
            error = true;
        }
        else
        {
            require1 = "|2|" + require1;
        }
        if (Player.Gold < gold)
        {
            require2 = "|7|" + require2;
            error = true;
        }
        else
        {
            require2 = "|2|" + require2;
        }
        string info = name + "\n" + before + "\n" + upgrade2 + "\n" + after + "\n" + percent + "\n" + require1 + "\n" + require2 + "\n" + bonusStr;
        Player.Menus.Clear();
        if (!error)
        {
            AddMenu(CommandMenu.COMBINE, "Nâng cấp");
        }
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm(info);
    }

    public override void DoCombine()
    {
        if (ItemCombine.Count > 3)
        {
            Player.Service.DialogMessage("Cần 1 trang bị, đá nâng cấp và đá bảo vệ");
            return;
        }
        if (!CollectItems(out Item? equip, out Item? stone, out Item? protect) || equip is null || stone is null || protect is null)
        {
            return;
        }
        int baseOptionId = BaseOptionIdForType(equip.Template.Type);
        ItemOption? itemOption = null;
        ItemOption? itemOption2 = null;
        int upgrade = 0;
        foreach (ItemOption option in equip.ItemOptions)
        {
            if (itemOption is null && option.Id == baseOptionId)
            {
                itemOption = option;
            }
            if (option.Id == 72)
            {
                upgrade = option.Param;
                itemOption2 = option;
            }
        }
        if (itemOption is null)
        {
            Player.Service.DialogMessage("Cần 1 trang bị, đá nâng cấp và đá bảo vệ");
            return;
        }
        if (upgrade < 6)
        {
            Player.Service.DialogMessage("Chỉ có thể nâng cấp trang bị từ cấp 6 trở lên");
            return;
        }
        if (upgrade >= MaxUpgrade)
        {
            Player.Service.DialogMessage("Trang bị đã đạt cấp tối đa");
            return;
        }
        int bonus = GetBonus(stone);
        if (bonus == 0)
        {
            return;
        }
        long gold = GoldRequire;
        int da = 1;
        if (Player.Gold < gold)
        {
            Player.Service.ServerMessage2("Không đủ vàng");
            return;
        }
        if (stone.Quantity < da)
        {
            Player.Service.ServerMessage2("Không đủ " + stone.Template.Name);
            return;
        }
        if (protect.Quantity < 1)
        {
            Player.Service.ServerMessage2("Không đủ " + protect.Template.Name);
            return;
        }
        Player.AddGold(-gold);
        Player.RemoveItem(stone.IndexUI, da);
        Player.RemoveItem(protect.IndexUI, 1);
        if (Roll(bonus, PercentReal[upgrade - 6]))
        {
            int param = itemOption.Param;
            int add = param / 10;
            if (add == 0)
            {
                add = 1;
            }
            if (itemOption2 is null)
            {
                itemOption2 = new ItemOption(72, 0);
                equip.AddItemOption(itemOption2);
            }
            itemOption2.Param++;
            itemOption.Param += add;
            Result(2);
            if (itemOption2.Param > 7)
            {
                Player.SaveData();
            }
        }
        else
        {
            Result(3);
        }
        Player.Service.RefreshItem(1, equip);
        Update();
    }
}
