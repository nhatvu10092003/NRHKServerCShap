// ============================================================================
// Tệp: NangCapChanThienTu.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ dùng Tinh thể, Ma quái và vàng để nâng cấp Chân thiên tử từ cấp 1 đến cấp 9.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ nâng cấp Chân thiên tử.</summary>
public sealed class NangCapChanThienTu : Combine
{
    // { tinh the, ma quai, percent display, percent real, bonus stat }
    private static readonly double[][] Data =
    {
        new double[] { 5, 20, 70, 30, 1 },
        new double[] { 10, 40, 50, 15, 2 },
        new double[] { 15, 60, 30, 10, 3 },
        new double[] { 20, 80, 20, 5, 4 },
        new double[] { 30, 120, 10, 3, 5 },
        new double[] { 40, 160, 5, 2, 6 },
        new double[] { 50, 200, 3, 1.5, 7 },
        new double[] { 75, 300, 2, 1, 8 }
    };

    private static readonly int[] StatIds = { 77, 103, 50 };
    private const long GoldRequire = 1_000_000_000;
    private const int MaxLevel = 9;

    public NangCapChanThienTu(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn Chân thiên tử và vật phẩm cần thiết\n"
            + "Sau đó chọn 'Nâng cấp'";
        Info2 = "Ta sẽ phù phép\n"
            + "Chân thiên tử của ngươi trở nên mạnh mẻ";
    }

    private void FindItems(out Item? chan, out Item? tinh, out Item? ma)
    {
        chan = null;
        tinh = null;
        ma = null;
        foreach (Item item in GetSelectedItems())
        {
            int id = item.Template.Id;
            if (id >= ItemNames.CHAN_THIEN_TU_CAP_1 && id <= ItemNames.CHAN_THIEN_TU_CAP_8)
            {
                chan = item;
            }
            else if (id == ItemNames.TINH_THE)
            {
                tinh = item;
            }
            else if (id == ItemNames.MA_QUAI)
            {
                ma = item;
            }
        }
    }

    public override void Confirm()
    {
        if (ItemCombine.Count > 3)
        {
            Player.Service.DialogMessage("Cần Chân thiên tử, Tinh thể và Ma quái");
            return;
        }
        FindItems(out Item? chan, out Item? tinh, out Item? ma);
        if (chan is null)
        {
            Player.Service.DialogMessage("Cần Chân thiên tử");
            return;
        }
        if (HasOption(chan, 93))
        {
            Player.Service.DialogMessage("Không thể nâng cấp Chân thiên tử có hạn sử dụng");
            return;
        }
        int level = chan.Template.Id - ItemNames.CHAN_THIEN_TU_CAP_1 + 1;
        if (level >= MaxLevel)
        {
            Player.Service.DialogMessage("Chân thiên tử đã đạt cấp tối đa");
            return;
        }
        int idx = level - 1;
        int requireTinh = (int)Data[idx][0];
        int requireMa = (int)Data[idx][1];
        if (tinh is null || ma is null || tinh.Quantity < requireTinh || ma.Quantity < requireMa)
        {
            Player.Service.DialogMessage($"Cần {requireTinh} Tinh thể và {requireMa} Ma quái");
            return;
        }
        double percentDisplay = Data[idx][2];
        string info = "|2|Chân Mệnh Thiên Tử Cấp " + level + " -> Cấp " + (level + 1) + "\n"
            + "Tỉ lệ thành công: " + PercentText(percentDisplay) + "%\n"
            + "Cần " + requireTinh + " Tinh thể\n"
            + "Cần " + requireMa + " Ma quái\n"
            + "Cần 1 tỷ vàng";
        Player.Menus.Clear();
        AddMenu(CommandMenu.COMBINE, "Nâng cấp\n1 lần", 1);
        if (tinh.Quantity >= requireTinh * 10 && ma.Quantity >= requireMa * 10 && Player.Gold >= GoldRequire * 10)
        {
            AddMenu(CommandMenu.COMBINE, "Nâng cấp\n10 lần", 10);
        }
        if (tinh.Quantity >= requireTinh * 100 && ma.Quantity >= requireMa * 100 && Player.Gold >= GoldRequire * 100)
        {
            AddMenu(CommandMenu.COMBINE, "Nâng cấp\n100 lần", 100);
        }
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm(info);
    }

    public override void DoCombine()
    {
        if (ItemCombine.Count > 3)
        {
            Player.Service.DialogMessage("Cần Chân thiên tử, Tinh thể và Ma quái");
            return;
        }
        FindItems(out Item? chan, out Item? tinh, out Item? ma);
        if (chan is null)
        {
            Player.Service.DialogMessage("Cần Chân thiên tử");
            return;
        }
        if (HasOption(chan, 93))
        {
            Player.Service.SendThongBao("Không thể nâng cấp Chân thiên tử có hạn sử dụng");
            return;
        }
        int level = chan.Template.Id - ItemNames.CHAN_THIEN_TU_CAP_1 + 1;
        if (level >= MaxLevel)
        {
            Player.Service.DialogMessage("Chân thiên tử đã đạt cấp tối đa");
            return;
        }
        int idx = level - 1;
        int requireTinh = (int)Data[idx][0];
        int requireMa = (int)Data[idx][1];
        if (tinh is null || ma is null)
        {
            Player.Service.DialogMessage($"Cần {requireTinh} Tinh thể và {requireMa} Ma quái");
            return;
        }
        int count = Count;
        if (tinh.Quantity < requireTinh * count || ma.Quantity < requireMa * count)
        {
            Player.Service.SendThongBao($"Cần {requireTinh * count} Tinh thể và {requireMa * count} Ma quái");
            return;
        }
        if (Player.Gold < GoldRequire * count)
        {
            Player.Service.SendThongBao($"Cần {count} tỷ vàng");
            return;
        }
        int usedTinh = 0;
        int usedMa = 0;
        long gold = 0;
        bool success = false;
        double percentReal = Data[idx][3];
        int originalCount = count;
        while (!success && count > 0 && usedTinh + requireTinh <= tinh.Quantity && usedMa + requireMa <= ma.Quantity)
        {
            int levelUp = chan.Template.Id - ItemNames.MA_QUAI;
            usedTinh += requireTinh;
            usedMa += requireMa;
            gold += GoldRequire;
            count--;
            success = Roll(percentReal, levelUp < 4 ? 100d : 200d);
        }
        Player.AddGold(-gold);
        Player.RemoveItem(tinh.IndexUI, usedTinh);
        Player.RemoveItem(ma.IndexUI, usedMa);
        if (success)
        {
            short nextId = (short)(chan.Template.Id + 1);
            var newItem = new Item(nextId) { Quantity = 1 };
            foreach (ItemOption op in chan.ItemOptions)
            {
                newItem.AddItemOption(new ItemOption(op.Id, op.Param));
            }
            int optionId = StatIds[Utils.Utils.NextInt(StatIds.Length)];
            int bonus = (int)Data[idx][4];
            ItemOption? opt = GetOption(newItem, optionId);
            if (opt is null)
            {
                newItem.AddItemOption(new ItemOption(optionId, bonus));
            }
            else
            {
                opt.Param += bonus;
            }
            newItem.IndexUI = chan.IndexUI;
            Player.ItemBag[chan.IndexUI] = newItem;
            Result(2);
            if (originalCount > 1)
            {
                int countUse = originalCount - count;
                Utils.Utils.SetTimeout(() => Player.Service.ServerMessage2($"Bạn đã đập {countUse} lần"), 1000);
            }
        }
        else
        {
            Result(3);
        }
        Player.Service.SetItemBag();
        Update();
    }
}
