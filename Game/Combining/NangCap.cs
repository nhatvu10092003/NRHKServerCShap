// ============================================================================
// Tệp: NangCap.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ nâng cấp trang bị bằng đá nâng cấp và đá bảo vệ (tối đa +8).
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ nâng cấp trang bị thường (tối đa +8).</summary>
public sealed class NangCap : Combine
{
    public static readonly double[] Percent = { 80, 50, 20, 10, 7, 5, 3, 1 };
    public static readonly double[] PercentReal = { 80, 50, 5, 5, 2, 2.2, 1, 1 };
    public const byte MaxUpgrade = 8;
    private const long GoldRequire = 100_000_000;
    private const int ProtectStoneId = 987;

    public NangCap(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn trang bị\n"
            + "(Áo,quần,găng,giày hoặc rada)\n"
            + "Chọn loại đá để nâng cấp\n"
            + "Có thể sử dụng thêm đã bảo vệ để tránh hạ cấp khi nâng cấp thất bại \n"
            + "Sau đó chọn 'Nâng cấp'";
        Info2 = "Ta sẽ phù phép\n"
            + "cho trang bị của ngươi\n"
            + "trở nên mạnh mẽ";
    }

    private static int StoneIdForType(int type)
    {
        switch (type)
        {
            case 0: return 223;
            case 1: return 222;
            case 2: return 224;
            case 3: return 221;
            case 4: return 220;
            default: return -1;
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
            else if (type == 14)
            {
                stone = item;
            }
            else
            {
                protect = item;
            }
        }
        if (protect is not null && protect.Template.Id != ProtectStoneId)
        {
            Player.Service.DialogMessage("Chỉ có thể thêm đá bảo vệ khi nâng cấp");
            return false;
        }
        if (equip is null || stone is null || stone.Id != StoneIdForType(equip.Template.Type))
        {
            Player.Service.DialogMessage("Cần 1 trang bị và đúng loại đá nâng cấp");
            return false;
        }
        return true;
    }

    public override void Confirm()
    {
        if (ItemCombine.Count > 3)
        {
            Player.Service.DialogMessage("Cần 1 trang bị, đúng loại đá nâng cấp đá bảo vệ (nếu có)");
            return;
        }
        if (!CollectItems(out Item? equip, out Item? stone, out Item? protect) || equip is null || stone is null)
        {
            return;
        }
        int baseOptionId = BaseOptionIdForType(equip.Template.Type);
        ItemOption? itemOption = null;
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
        if (itemOption is null)
        {
            Player.Service.DialogMessage("Cần 1 trang bị và đúng loại đá nâng cấp");
            return;
        }
        if (upgrade >= MaxUpgrade)
        {
            Player.Service.DialogMessage("Trang bị đã đạt cấp tối đa");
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
        int da = equip.Template.Level + upgrade + 1;
        string name = "|2|" + equip.Template.Name + " (+" + upgrade + ")";
        string before = "|0|" + OptionString(itemOption);
        string upgrade2 = "|2|Sau khi nâng cấp (+" + (upgrade + 1) + ")";
        string after = "|1|" + OptionString(itemOption2);
        string percent = "|2|Tỉ lệ thành công: " + PercentText(Percent[upgrade]) + "%";
        string require1 = "Cần " + da + " " + stone.Template.Name;
        string require2 = "Cần " + Utils.Utils.CurrencyFormat(gold) + " vàng";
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
        string info = name + "\n" + before + "\n" + upgrade2 + "\n" + after + "\n" + percent + "\n" + require1 + "\n" + require2;
        if (upgrade == 2 || upgrade == 4 || upgrade == 6 || upgrade == 7)
        {
            info += "\n|2|Nếu thất bại sẽ rớt xuống (+" + (upgrade - 1) + ")";
            info += "\n|2|Nếu có đá bảo vệ thì thất bại sẽ không bị hạ cấp";
        }
        Player.Menus.Clear();
        if (!error)
        {
            AddMenu(CommandMenu.COMBINE, "Nâng cấp");
        }
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm(info);
        _ = protect;
    }

    public override void DoCombine()
    {
        if (ItemCombine.Count > 3)
        {
            Player.Service.DialogMessage("Cần 1 trang bị, đúng loại đá nâng cấp và đá bảo vệ (nếu có)");
            return;
        }
        if (!CollectItems(out Item? equip, out Item? stone, out Item? protect) || equip is null || stone is null)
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
            Player.Service.DialogMessage("Cần 1 trang bị và đúng loại đá nâng cấp");
            return;
        }
        if (upgrade >= MaxUpgrade)
        {
            Player.Service.DialogMessage("Trang bị đã đạt cấp tối đa");
            return;
        }
        int param = itemOption.Param;
        int add = param / 10;
        if (add == 0)
        {
            add = 1;
        }
        double percent = PercentReal[upgrade];
        long gold = GoldRequire;
        int da = equip.Template.Level + upgrade + 1;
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
        Player.AddGold(-gold);
        Player.RemoveItem(stone.IndexUI, da);
        if (protect is not null)
        {
            Player.RemoveItem(protect.IndexUI, 1);
        }
        if (Roll(percent, 100.0))
        {
            if (itemOption2 is null)
            {
                itemOption2 = new ItemOption(72, 0);
                equip.AddItemOption(itemOption2);
            }
            itemOption2.Param++;
            itemOption.Param += add;
            Result(2);
            BoMongService.OnEquipmentUpgraded(Player);
            if (itemOption2.Param > 7)
            {
                Player.SaveData();
            }
        }
        else
        {
            if (upgrade == 2 || upgrade == 4 || upgrade == 6 || upgrade == 7)
            {
                if (protect is not null)
                {
                    Player.Service.ServerMessage2("Bạn đã sử dụng đá nâng cấp nên cấp độ không bị giảm");
                }
                else
                {
                    itemOption.Param -= add;
                    if (itemOption2 is not null)
                    {
                        itemOption2.Param--;
                    }
                }
            }
            Result(3);
        }
        Player.Service.RefreshItem(1, equip);
        Update();
    }
}
