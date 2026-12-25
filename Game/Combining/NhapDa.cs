// ============================================================================
// Tệp: NhapDa.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ nhập 10 mảnh đá vụn và 1 bình nước phép thành 1 viên đá nâng cấp ngẫu nhiên.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ nhập đá vụn thành đá nâng cấp.</summary>
public sealed class NhapDa : Combine
{
    private const int GoldRequire = 2000;
    private static readonly int[] StoneIds = { 220, 221, 222, 223, 224 };

    public NhapDa(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn 10 mảnh đá vụn\n"
            + "Chọn 1 bình nước phép\n"
            + "Sau đó chọn 'Làm phép'";
        Info2 = "Ta sẽ phù phép\n"
            + "cho 10 mảnh đá vụn\n"
            + "trở thành 1 đá nâng cấp";
    }

    public override void Confirm()
    {
        Item? shard = null;
        Item? bottle = null;
        foreach (Item item in GetSelectedItems())
        {
            if (item.Id == 225)
            {
                shard = item;
            }
            if (item.Id == 226)
            {
                bottle = item;
            }
        }
        if (shard is null || bottle is null)
        {
            Player.Service.DialogMessage("Cần 10 mảnh đá vụn và 1 bình nước phép");
            return;
        }
        string require1 = "Cần 10 Mảnh đá vụn";
        string require2 = "Cần 1 Bình nước phép";
        string require3 = "Cần 2 k vàng";
        string receive = "|2|Con có muốn biến 10 mảnh đá vụn\nthành 1 viên đá nâng cấp ngẫu nhiên";
        Player.Menus.Clear();
        bool error = false;
        if (shard.Quantity < 10)
        {
            require1 = "|7|" + require1;
            error = true;
        }
        else
        {
            require1 = "|1|" + require1;
        }
        if (bottle.Quantity < 1)
        {
            require2 = "|7|" + require2;
            error = true;
        }
        else
        {
            require2 = "|1|" + require2;
        }
        if (Player.Gold < GoldRequire)
        {
            require3 = "|7|" + require3;
            error = true;
        }
        else
        {
            require3 = "|2|" + require3;
        }
        if (!error)
        {
            AddMenu(CommandMenu.COMBINE, "Làm phép\n2 k vàng");
        }
        string info = receive + "\n" + require1 + "\n" + require2 + "\n" + require3;
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm(info);
    }

    public override void DoCombine()
    {
        if (Player.Gold < GoldRequire)
        {
            Player.Service.SendThongBao("Không đủ vàng.");
            return;
        }
        Item? shard = null;
        Item? bottle = null;
        foreach (Item item in GetSelectedItems())
        {
            if (item.Id == 225 && item.Quantity >= 10)
            {
                shard = item;
            }
            if (item.Id == 226 && item.Quantity >= 1)
            {
                bottle = item;
            }
        }
        if (shard is null || bottle is null)
        {
            Player.Service.DialogMessage("Cần 10 mảnh đá vụn và 1 bình nước phép");
            return;
        }
        Player.RemoveItem(shard.IndexUI, 10);
        Player.RemoveItem(bottle.IndexUI, 1);
        int id = StoneIds[Utils.Utils.NextInt(StoneIds.Length)];
        var itemResult = new Item((short)id) { Quantity = 1 };
        itemResult.SetDefaultOptions();
        Result(4, itemResult.Template.IconId);
        Player.AddGold(-GoldRequire);
        Player.AddItem(itemResult);
        Update();
    }
}
