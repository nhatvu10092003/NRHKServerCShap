// ============================================================================
// Tệp: NangOptionPorata.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ dùng 99 Mảnh hồn bông tai, 1 Đá xanh lam và 100 triệu vàng để thêm chỉ số ngẫu nhiên cho Bông tai Porata cấp 2.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ nâng chỉ số Bông tai Porata cấp 2.</summary>
public sealed class NangOptionPorata : Combine
{
    public const int Percent = 100;
    public static readonly int[] Require = { 1, 99, 1 };
    public static readonly int[] Options = { 50, 77, 103, 94, 108, 14, 5, 80, 81, 97 };
    private const long FeeGold = 100_000_000;

    public NangOptionPorata(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn bông tai Porata\n"
            + "Chọn mảnh hồn bông tai porate số lượng 99 cái và đá xanh lam để nâng cấp.\n"
            + "Sau đó chọn 'Nâng cấp chỉ số'";
        Info2 = "Ta sẽ phù phép\n"
            + "Cho bông tai Porata cấp 2 của ngươi\n"
            + "có 1 chỉ số ngẫu nhiên";
    }

    private static string RequirementText()
        => $"Cần {Require[0]} bông tai Porata cấp 2, {Require[1]} mảnh hồn bông tai, {Require[2]} đá xanh lam và 100tr vàng";

    private bool CollectItems(out Item? porata, out Item? fragment, out Item? stone)
    {
        porata = null;
        fragment = null;
        stone = null;
        string text = RequirementText();
        if (ItemCombine.Count != 3)
        {
            Player.Service.DialogMessage(text);
            return false;
        }
        foreach (Item item in GetSelectedItems())
        {
            int id = item.Template.Id;
            if (id == ItemNames.BONG_TAI_PORATA_CAP_2 || id == ItemNames.BONG_TAI_PORATA_CAP_3)
            {
                porata = item;
            }
            if (id == ItemNames.MANH_HON_BONG_TAI)
            {
                fragment = item;
            }
            if (id == ItemNames.DA_XANH_LAM)
            {
                stone = item;
            }
        }
        if (porata is null || fragment is null || stone is null)
        {
            Player.Service.DialogMessage(text);
            return false;
        }
        if (fragment.Quantity < Require[1])
        {
            Player.Service.DialogMessage(text);
            return false;
        }
        if (Player.Gold < FeeGold)
        {
            Player.Service.DialogMessage(text);
            return false;
        }
        return true;
    }

    public override void Confirm()
    {
        if (!CollectItems(out Item? porata, out _, out _) || porata is null)
        {
            return;
        }
        string info = "|2|" + $"{porata.Template.Name} [+{2}]" + "\n"
            + $"Tỉ lệ thành công: {Percent}%" + "\n"
            + $"Cần {Require[1]} Mảnh hồn bông tai" + "\n"
            + $"Cần {Require[2]} đá xanh lam" + "\n"
            + "|1|" + $"+{1} Chỉ số ngâu nhiên";
        Player.Menus.Clear();
        AddMenu(CommandMenu.COMBINE, "Nâng cấp\n 100tr vàng");
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm(info);
    }

    public override void DoCombine()
    {
        if (!CollectItems(out Item? porata, out Item? fragment, out Item? stone)
            || porata is null || fragment is null || stone is null)
        {
            return;
        }
        Player.RemoveItem(fragment.IndexUI, Require[1]);
        Player.RemoveItem(stone.IndexUI, Require[2]);
        Player.SubGold(FeeGold);
        if (Utils.Utils.NextInt(100) < Percent)
        {
            int index = -1;
            for (int i = 0; i < porata.ItemOptions.Count; i++)
            {
                if (porata.ItemOptions[i].Id == 72)
                {
                    index = i;
                    break;
                }
            }
            if (index != -1)
            {
                int idOpt = Options[Utils.Utils.NextInt(Options.Length)];
                int param = NextIntRange(3, 10);
                var add = new ItemOption(idOpt, param);
                index++;
                if (index >= porata.ItemOptions.Count)
                {
                    porata.AddItemOption(add);
                }
                else
                {
                    PutOption(porata, index, add);
                }
            }
            Result(2);
        }
        else
        {
            Result(3);
        }
        Player.Service.SetItemBag();
        Update();
    }
}
