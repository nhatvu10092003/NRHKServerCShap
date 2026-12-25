// ============================================================================
// Tệp: NangCapLinhThu.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ dùng Hồn linh thú để tăng kinh nghiệm và nâng cấp Linh thú bậc 1.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ nâng cấp Linh thú bậc 1.</summary>
public sealed class NangCapLinhThu : Combine
{
    public NangCapLinhThu(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn Linh thú bậc 1\n"
            + "và Hồn linh thú\n"
            + "Sau đó chọn 'Nâng cấp'";
        Info2 = "Ta sẽ nâng cấp linh thú giúp ngươi";
    }

    private void FindItems(out Item? linhthu, out Item? soul)
    {
        linhthu = null;
        soul = null;
        foreach (Item item in GetSelectedItems())
        {
            if (item.Template.Type == Item.TypePetBayBac1)
            {
                linhthu = item;
            }
            else if (item.Template.Id == ItemNames.HON_LINH_THU)
            {
                soul = item;
            }
        }
    }

    public override void Confirm()
    {
        FindItems(out Item? linhthu, out Item? soul);
        string info = "Cần 1 Linh thú bậc 1 và Hồn linh thú";
        bool ok = linhthu is not null && soul is not null;
        Player.Menus.Clear();
        if (ok)
        {
            AddMenu(CommandMenu.COMBINE, "Nâng 1 lần", 1);
            AddMenu(CommandMenu.COMBINE, "Nâng 10 lần", 10);
            AddMenu(CommandMenu.COMBINE, "Nâng 50 lần", 50);
            AddMenu(CommandMenu.COMBINE, "Nâng 100 lần", 100);
            AddMenu(CommandMenu.COMBINE, "Nâng 500 lần", 500);
        }
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm(info);
    }

    public override void DoCombine()
    {
        FindItems(out Item? linhthu, out Item? soul);
        if (linhthu is null || soul is null)
        {
            Player.Service.SendThongBao("Vật phẩm không đủ");
            return;
        }
        ExpLinhThu(linhthu, soul, Count);
    }

    private void ExpLinhThu(Item linhthuBac1, Item honLinhThu, int soLuong)
    {
        if (linhthuBac1 is null || honLinhThu is null)
        {
            return;
        }
        if (soLuong <= 0)
        {
            return;
        }
        int remain = GetMaxExp(linhthuBac1) - GetExp(linhthuBac1);
        soLuong = remain >= soLuong ? soLuong : remain;
        if (honLinhThu.Quantity < soLuong)
        {
            Player.Service.DialogMessage("Thiếu vật phẩm để thực hiện ");
            return;
        }
        Item? itemStart = SetExp(linhthuBac1, soLuong);
        if (itemStart is not null)
        {
            Player.RemoveItem(honLinhThu.IndexUI, soLuong);
            Player.Service.SetItemBag();
            Result(5, honLinhThu.Template.IconId);
            Update();
        }
    }

    private static int GetMaxExp(Item item)
    {
        foreach (ItemOption op in item.ItemOptions)
        {
            switch (op.Id)
            {
                case 227:
                    return 30;
                case 228:
                    return 50;
                case 229:
                    return 100;
                case 230:
                    return 200;
                case 231:
                    return 400;
                case 232:
                    return 750;
                case 233:
                    return 1500;
            }
        }
        return 30;
    }

    private static int GetExp(Item item)
    {
        foreach (ItemOption op in item.ItemOptions)
        {
            if (op.Id >= 227 && op.Id <= 233)
            {
                return op.Param;
            }
        }
        return 0;
    }

    private Item? SetExp(Item linhthu, int expUp)
    {
        if (FindLevel(linhthu) == 7)
        {
            Player.Service.SendThongBao("Linh thú đã đạt cấp tối đa , Hãy tiến hành nâng bậc ");
            return null;
        }
        if (!FindExpOption(linhthu))
        {
            var opadd = new ItemOption(227, expUp);
            linhthu.ItemOptions.Add(opadd);
            if (expUp >= 30)
            {
                UpdateOption(linhthu);
            }
            return linhthu;
        }
        if (GetExp(linhthu) + expUp < GetMaxExp(linhthu))
        {
            PlusExp(linhthu, expUp);
            return linhthu;
        }
        if (GetExp(linhthu) + expUp >= GetMaxExp(linhthu))
        {
            UpdateOption(linhthu);
            return linhthu;
        }
        return null;
    }

    private static void PlusExp(Item linhthu, int exp)
    {
        foreach (ItemOption op in linhthu.ItemOptions)
        {
            if (op.Id >= 227 && op.Id <= 233)
            {
                op.Param += exp;
            }
        }
    }

    private static void UpdateOption(Item linhthu)
    {
        ItemOption? opUpdate = null;
        ItemOption? opLevel = null;
        foreach (ItemOption op in linhthu.ItemOptions)
        {
            if (op.Id >= 227 && op.Id <= 233)
            {
                opUpdate = op;
            }
            if (op.Id == 72)
            {
                opLevel = op;
            }
        }
        if (opLevel is not null)
        {
            linhthu.ItemOptions.Remove(opLevel);
        }
        linhthu.ItemOptions.Add(new ItemOption(72, GetLevel(linhthu)));
        if (opUpdate is not null)
        {
            linhthu.ItemOptions.Remove(opUpdate);
            foreach (ItemOption op in linhthu.ItemOptions)
            {
                if (op.Id != 72)
                {
                    op.Param += 1;
                }
            }
            if (opUpdate.Id <= 232)
            {
                linhthu.ItemOptions.Add(new ItemOption(opUpdate.Id + 1, 0));
            }
        }
    }

    private static int GetLevel(Item item)
    {
        foreach (ItemOption op in item.ItemOptions)
        {
            switch (op.Id)
            {
                case 227:
                    return 1;
                case 228:
                    return 2;
                case 229:
                    return 3;
                case 230:
                    return 4;
                case 231:
                    return 5;
                case 232:
                    return 6;
                case 233:
                    return 7;
            }
        }
        return 0;
    }

    private static int FindLevel(Item item)
    {
        foreach (ItemOption op in item.ItemOptions)
        {
            if (op.Id == 72)
            {
                return op.Param;
            }
        }
        return -1;
    }

    private static bool FindExpOption(Item item)
    {
        foreach (ItemOption op in item.ItemOptions)
        {
            if (op.Id >= 227 && op.Id <= 233)
            {
                return true;
            }
        }
        return false;
    }
}
