// ============================================================================
// Tệp: EpPhaLe.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ ép sao pha lê vào trang bị có lỗ sao bằng ngọc rồng hoặc sao pha lê.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ ép sao pha lê cho trang bị.</summary>
public sealed class EpPhaLe : Combine
{
    public static readonly int[][] Ability =
    {
        new[] { 108, 2 }, new[] { 94, 2 }, new[] { 50, 3 }, new[] { 81, 5 },
        new[] { 80, 5 }, new[] { 103, 5 }, new[] { 77, 5 }
    };

    private const int GemRequire = 10;
    private const string InvalidText = "Cần 1 trang bị có lỗ sao và 1 loại ngọc để ép vào";

    public EpPhaLe(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn trang bị\n"
            + "(Áo, quần, găng, giày hoặc rada) có ô đặt sao pha lê\n"
            + "Chọn loại có sao pha lê\n"
            + "Sau đó chọn 'Nâng cấp'";
        Info2 = "Ta sẽ phù phép\n"
            + "cho trang bị của ngươi\n"
            + "trở nên mạnh mẽ";
    }

    private bool CollectItems(out Item? equipment, out Item? gem, out ItemOption? socketOption, out ItemOption? starOption)
    {
        equipment = null;
        gem = null;
        socketOption = null;
        starOption = null;
        if (ItemCombine.Count != 2)
        {
            Player.Service.DialogMessage(InvalidText);
            return false;
        }
        Item? first = GetSelectedItem(ItemCombine[0]);
        Item? second = GetSelectedItem(ItemCombine[1]);
        if (first is not null)
        {
            if (first.Template.Type < 5 || first.Template.Type == 32)
            {
                equipment = first;
                gem = second;
            }
            else
            {
                equipment = second;
                gem = first;
            }
        }
        bool invalidGem = gem is null
            || (!(gem.Id >= 14 && gem.Id <= 20)
                && !(gem.Id >= 441 && gem.Id <= 447)
                && gem.Id != ItemNames.SAO_PHA_LE_964
                && gem.Id != ItemNames.SAO_PHA_LE_965);
        if (equipment is null || gem is null || invalidGem)
        {
            Player.Service.DialogMessage(InvalidText);
            return false;
        }
        foreach (ItemOption option in equipment.ItemOptions)
        {
            if (option.Id == 107)
            {
                socketOption = option;
            }
            if (option.Id == 102)
            {
                starOption = option;
            }
        }
        if (socketOption is null || (starOption is not null && starOption.Param >= socketOption.Param))
        {
            Player.Service.DialogMessage(InvalidText);
            return false;
        }
        return true;
    }

    private bool TryResolveGem(Item gem, out int id, out int param)
    {
        id = 0;
        param = 0;
        if (gem.Id >= 14 && gem.Id <= 20)
        {
            int[] info = Ability[gem.Id - 14];
            id = info[0];
            param = info[1];
            return true;
        }
        if (gem.ItemOptions.Count == 0)
        {
            return false;
        }
        ItemOption first = gem.ItemOptions[0];
        id = first.Id;
        param = first.Param;
        return true;
    }

    public override void Confirm()
    {
        if (!CollectItems(out Item? equipment, out Item? gem, out ItemOption? socketOption, out ItemOption? starOption)
            || equipment is null || gem is null)
        {
            return;
        }
        _ = socketOption;
        _ = starOption;
        if (!TryResolveGem(gem, out int id, out int param))
        {
            Player.Service.DialogMessage(InvalidText);
            return;
        }
        ItemOption? existing = GetOption(equipment, id);
        ItemOption option3 = existing is null
            ? new ItemOption(id, param)
            : new ItemOption(id, existing.Param + param);
        var list = new List<ItemOption>();
        foreach (ItemOption option in equipment.ItemOptions)
        {
            if (option.Id != id)
            {
                list.Add(option);
            }
        }
        list.Add(option3);
        string name = equipment.Template.Name;
        string require = "Cần " + GemRequire + " ngọc";
        string detail = string.Empty;
        bool error = false;
        foreach (ItemOption option in list)
        {
            if (option.Id == 102 || option.Id == 107)
            {
                continue;
            }
            string optionStr = OptionString(option);
            if (!string.IsNullOrEmpty(optionStr))
            {
                if (option.Id == id)
                {
                    detail += "|1|" + optionStr + "\n";
                }
                else
                {
                    detail += "|0|" + optionStr + "\n";
                }
            }
        }
        if (Player.GetTotalGem() < GemRequire)
        {
            require = "|7|" + require;
            error = true;
        }
        else
        {
            require = "|2|" + require;
        }
        string info = name + "\n" + detail + require;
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
        if (!CollectItems(out Item? equipment, out Item? gem, out ItemOption? option1, out ItemOption? option2)
            || equipment is null || gem is null || option1 is null)
        {
            return;
        }
        if (Player.GetTotalGem() < GemRequire)
        {
            Player.Service.ServerMessage2("Không đủ ngọc");
            return;
        }
        if (!TryResolveGem(gem, out int id, out int param))
        {
            Player.Service.DialogMessage(InvalidText);
            return;
        }
        SubTotalGem(GemRequire);
        Player.RemoveItem(gem.IndexUI, 1);
        ItemOption? existing = GetOption(equipment, id);
        ItemOption option3 = existing is null
            ? new ItemOption(id, param)
            : new ItemOption(id, existing.Param + param);
        var list = new List<ItemOption>();
        foreach (ItemOption option in equipment.ItemOptions)
        {
            if (option.Id != id && option.Id != 107 && option.Id != 102)
            {
                list.Add(option);
            }
        }
        list.Add(option1);
        if (option2 is null)
        {
            option2 = new ItemOption(102, 0);
        }
        option2.Param++;
        list.Add(option2);
        list.Add(option3);
        equipment.ItemOptions.Clear();
        equipment.ItemOptions.AddRange(list);
        Result(2);
        Player.Service.RefreshItem(1, equipment);
        Update();
    }

    private void SubTotalGem(int gem)
    {
        if (Player.Diamond >= gem)
        {
            Player.SubDiamond(gem);
            return;
        }
        int remain = gem - Player.Diamond;
        if (Player.Diamond > 0)
        {
            Player.SubDiamond(Player.Diamond);
        }
        Player.SubDiamondLock(Math.Min(remain, Player.DiamondLock));
    }
}
