// ============================================================================
// Tệp: NangItemDeTu.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ dùng đá nâng cấp Chân mệnh thiên tử và vàng để nâng cấp trang bị đệ tử.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ nâng cấp trang bị đệ tử (Chân mệnh thiên tử).</summary>
public sealed class NangItemDeTu : Combine
{
    private const int MaxUpgrade = 8;
    private const int StoneHpId = 2275;
    private const int StoneKiId = 2276;
    private const int StoneSdId = 2277;
    private const int ItemDeTuHpId = 2239;
    private const int ItemDeTuKiId = 2272;
    private const int ItemDeTuSdId = 2273;
    private const int RequireStone = 20;

    public static readonly double[] PercentReal = { 50, 20, 10, 5, 0.5, 0.25, 0.125, 0.0625 };
    public static readonly double[] Percent = { 80, 60, 20, 10, 3, 2, 1, 0.5 };
    public static readonly int[] Da = { 15, 16, 17, 18, 19, 20, 21, 22 };
    public static readonly int[] Gold = { 10, 20, 40, 80, 140, 220, 320, 500 };

    private static readonly int[] HpMp = { 1, 1, 2, 3, 5, 7, 9, 12 };
    private static readonly int[] Sd = { 1, 1, 2, 2, 3, 3, 5, 7 };

    public NangItemDeTu(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn trang bị\n"
            + "(đặc biệt của đệ tử)\n"
            + "Chọn loại đá để nâng cấp \n"
            + "Sau đó chọn 'Nâng cấp'";
        Info2 = "Ta sẽ phù phép\n"
            + "cho trang bị của ngươi\n"
            + "trở nên mạnh mẽ";
    }

    private static int TempIdRequire(Item? item)
    {
        if (item is null)
        {
            return -1;
        }
        if (item.Template.Id == ItemDeTuHpId)
        {
            return StoneHpId;
        }
        if (item.Template.Id == ItemDeTuKiId)
        {
            return StoneKiId;
        }
        if (item.Template.Id == ItemDeTuSdId)
        {
            return StoneSdId;
        }
        return -1;
    }

    private void FindItems(out Item? equip, out Item? stone)
    {
        equip = null;
        stone = null;
        List<Item> items = GetSelectedItems();
        foreach (Item item in items)
        {
            if (IsDeTu(item.Template))
            {
                equip = item;
            }
        }
        int require = TempIdRequire(equip);
        foreach (Item item in items)
        {
            if (item.Template.Id == require)
            {
                stone = item;
            }
        }
    }

    public override void Confirm()
    {
        if (ItemCombine.Count != 2)
        {
            Player.Service.DialogMessage("Cần 1 trang bị và đúng loại đá nâng cấp");
            return;
        }
        FindItems(out Item? equip, out Item? stone);
        if (equip is null)
        {
            Player.Service.DialogMessage("Trang bị không phù hợp - thiếu Chân mệnh thiên tử");
            return;
        }
        if (stone is null)
        {
            Player.Service.DialogMessage("Trang bị không phù hợp - thiếu đá nâng cấp hoặc loại đá nâng cấp không đúng để nâng Chân mệnh thiên tử");
            return;
        }
        int upgrade = 0;
        foreach (ItemOption option in equip.ItemOptions)
        {
            if (option.Id == 72)
            {
                upgrade = option.Param;
            }
        }
        if (upgrade >= MaxUpgrade)
        {
            Player.Service.DialogMessage("Trang bị đã đạt cấp tối đa");
            return;
        }
        string options = string.Empty;
        int options2 = 0;
        if (stone.Template.Id == StoneHpId)
        {
            options = "% HP";
            options2 = HpMp[upgrade];
        }
        if (stone.Template.Id == StoneKiId)
        {
            options = "% KI";
            options2 = HpMp[upgrade];
        }
        if (stone.Template.Id == StoneSdId)
        {
            options = "% SD";
            options2 = Sd[upgrade];
        }
        long gold = Gold[upgrade] * 1_000_000L;
        int da = RequireStone;
        string name = "|2|" + equip.Template.Name + " (+" + upgrade + ")";
        string upgrade2 = "|2|Sau khi nâng cấp (+" + (upgrade + 1) + ")";
        string percent = "|2|Tỉ lệ thành công: " + PercentText(Percent[upgrade]) + "%";
        string require1 = "Cần " + da + " " + stone.Template.Name;
        string require2 = "Cần " + Utils.Utils.CurrencyFormat(gold) + " vàng";
        string output = "Sau khi tăng cấp thành công: +" + options2 + options;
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
        string info = name + "\n" + upgrade2 + "\n" + percent + "\n" + require1 + "\n" + require2 + "\n" + output;
        Player.Menus.Clear();
        if (!error)
        {
            AddMenu(CommandMenu.COMBINE, "Nâng cấp", 1);
            AddMenu(CommandMenu.COMBINE, "Nâng cấp 10 lần", 10);
            AddMenu(CommandMenu.COMBINE, "Nâng cấp 100 lần", 100);
            AddMenu(CommandMenu.COMBINE, "Nâng cấp tới cấp tiếp theo", int.MaxValue);
        }
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm(info);
    }

    public override void DoCombine()
    {
        if (ItemCombine.Count != 2)
        {
            Player.Service.DialogMessage("Cần 1 trang bị và đúng loại đá nâng cấp");
            return;
        }
        FindItems(out Item? equip, out Item? stone);
        if (equip is null)
        {
            Player.Service.DialogMessage("Trang bị không phù hợp - thiếu Chân mệnh thiên tử");
            return;
        }
        if (stone is null)
        {
            Player.Service.DialogMessage("Trang bị không phù hợp - thiếu đá nâng cấp hoặc loại đá nâng cấp không đúng để nâng Chân mệnh thiên tử");
            return;
        }
        int upgrade = 0;
        ItemOption? op72 = null;
        ItemOption? op102 = null;
        ItemOption? op107 = null;
        foreach (ItemOption option in equip.ItemOptions)
        {
            if (option.Id == 72)
            {
                upgrade = option.Param;
                op72 = option;
            }
            if (option.Id == 102)
            {
                op102 = option;
            }
            if (option.Id == 107)
            {
                op107 = option;
            }
        }
        if (upgrade >= MaxUpgrade)
        {
            Player.Service.DialogMessage("Trang bị đã đạt cấp tối đa");
            return;
        }
        long gold = Gold[upgrade] * 1_000_000L;
        int da = RequireStone;
        int totalDa = 0;
        long totalGold = 0;
        bool flagCheck = false;
        double percent = PercentReal[upgrade];
        for (int i = 0; i < Count && !flagCheck; i++)
        {
            if (stone.Quantity < totalDa + da)
            {
                break;
            }
            if (Player.Gold < totalGold + gold)
            {
                break;
            }
            totalGold += gold;
            totalDa += da;
            if (Roll(percent, 100))
            {
                flagCheck = true;
                int optionId = 0;
                int optionParam = 0;
                if (stone.Template.Id == StoneHpId)
                {
                    optionId = 77;
                    optionParam = HpMp[upgrade];
                }
                if (stone.Template.Id == StoneKiId)
                {
                    optionId = 103;
                    optionParam = HpMp[upgrade];
                }
                if (stone.Template.Id == StoneSdId)
                {
                    optionId = 50;
                    optionParam = Sd[upgrade];
                }
                bool flag = false;
                foreach (ItemOption option in equip.ItemOptions)
                {
                    if (option.Id == optionId)
                    {
                        option.Param += optionParam;
                        flag = true;
                        break;
                    }
                }
                if (!flag)
                {
                    equip.ItemOptions.Add(new ItemOption(optionId, optionParam));
                }
                if (op72 is null)
                {
                    equip.ItemOptions.Add(new ItemOption(72, 1));
                }
                else
                {
                    op72.Param++;
                }
                if (op102 is null)
                {
                    equip.ItemOptions.Add(new ItemOption(102, 1));
                }
                else
                {
                    op102.Param++;
                }
                if (op107 is null)
                {
                    equip.ItemOptions.Add(new ItemOption(107, 1));
                }
                else
                {
                    op107.Param++;
                }
            }
        }
        if (flagCheck)
        {
            Result(2);
            if (upgrade > 7)
            {
                Player.SaveData();
            }
        }
        else
        {
            Result(3);
        }
        Player.AddGold(-totalGold);
        Player.RemoveItem(stone.IndexUI, totalDa);
        Player.Service.RefreshItem(1, equip);
        Update();
    }
}
