// ============================================================================
// Tệp: NangChiSoLinhThu.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Nghiệp vụ dùng Đá ma thuật và vàng để nâng chỉ số Linh thú bậc 2 theo hệ thống cân bằng pity.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;

namespace NgocRongHoanKy.Game.Combining;

/// <summary>Nghiệp vụ nâng chỉ số Linh thú bậc 2.</summary>
public sealed class NangChiSoLinhThu : Combine
{
    private const long RequireGold = 500_000_000;
    private static readonly int[] OptionIds = { 234, 235, 236 };
    private static readonly int[] OptionParams = { 5, 5, 3 };
    private const int MaxCount = 8;

    private const int BaseWeight = 100;
    private const int PityMultiplier = 75;
    private const int MinWeight = 25;
    private const bool EnableProgressivePity = true;
    private const int CountOptionId = 107;
    private const int TotalOptionId = 102;

    public NangChiSoLinhThu(Player player) : base(player)
    {
        Info = "Vào hành trang\n"
            + "Chọn Linh thú bậc 2\n"
            + "và Đá ma thuật\n"
            + "Sau đó chọn 'Nâng cấp'";
        Info2 = "Ta sẽ nâng cấp linh thú giúp ngươi với hệ thống cân bằng";
    }

    private void FindItems(out Item? pet, out Item? stone)
    {
        pet = null;
        stone = null;
        foreach (Item item in GetSelectedItems())
        {
            if (item.Template.Type == Item.TypePetBayBac2)
            {
                pet = item;
            }
            else if (item.Template.Id == ItemNames.DA_MA_THUAT)
            {
                stone = item;
            }
        }
    }

    private static int GetCount(Item item)
    {
        ItemOption? op = GetOption(item, CountOptionId);
        return op is null ? 0 : op.Param;
    }

    private static void UpdateCounterOption(Item pet, int optionId, int value)
    {
        ItemOption? countOp = GetOption(pet, optionId);
        if (countOp is null)
        {
            pet.AddItemOption(new ItemOption(optionId, value));
        }
        else
        {
            countOp.Param = value;
        }
    }

    public override void Confirm()
    {
        FindItems(out Item? pet, out Item? stone);
        if (pet is null)
        {
            ShowCancel("Không tìm thấy Linh thú bậc 2");
            return;
        }
        if (stone is null)
        {
            ShowCancel("Không tìm thấy Đá ma thuật");
            return;
        }
        if (GetCount(pet) >= MaxCount)
        {
            ShowCancel("Linh thú đã đạt giới hạn nâng chỉ số");
            return;
        }
        string info = "Cần Linh thú bậc 2, Đá ma thuật và 500tr vàng\n";
        bool ok = stone.Quantity >= 1 && Player.Gold >= RequireGold && GetCount(pet) < MaxCount;
        Player.Menus.Clear();
        if (ok)
        {
            AddMenu(CommandMenu.COMBINE, "Nâng chỉ số");
        }
        AddMenu(CommandMenu.CANCEL, "Từ chối");
        SendOpenUiConfirm(info);
    }

    public override void DoCombine()
    {
        FindItems(out Item? pet, out Item? stone);
        if (pet is null || stone is null || stone.Quantity < 1
            || Player.Gold < RequireGold || GetCount(pet) >= MaxCount)
        {
            Player.Service.SendThongBao("Vật phẩm hoặc vàng không đủ");
            return;
        }
        Player.RemoveItem(stone.IndexUI, 1);
        Player.AddGold(-RequireGold);

        int count = GetCount(pet) + 1;
        UpdateCounterOption(pet, CountOptionId, count);
        UpdateCounterOption(pet, TotalOptionId, count);

        int selectedIndex = SelectOptionWithPity(pet);
        int optId = OptionIds[selectedIndex];
        int param = OptionParams[selectedIndex];
        ItemOption? op = GetOption(pet, optId);
        if (op is not null)
        {
            op.Param += param;
        }
        else
        {
            pet.AddItemOption(new ItemOption(optId, param));
        }
        Player.Service.RefreshItem(1, pet);
        Result(2);
        Update();
    }

    private int SelectOptionWithPity(Item pet)
    {
        int totalUpgrades = GetCount(pet);
        if (totalUpgrades == 0)
        {
            return Utils.Utils.NextInt(OptionIds.Length);
        }
        int[] optionCounts = new int[OptionIds.Length];
        for (int i = 0; i < OptionIds.Length; i++)
        {
            ItemOption? op = GetOption(pet, OptionIds[i]);
            optionCounts[i] = op is not null ? op.Param / OptionParams[i] : 0;
        }
        int[] pityWeights = CalculatePityWeights(optionCounts, totalUpgrades);
        int totalWeight = 0;
        foreach (int weight in pityWeights)
        {
            totalWeight += weight;
        }
        if (totalWeight <= 0)
        {
            return Utils.Utils.NextInt(OptionIds.Length);
        }
        int randomValue = Utils.Utils.NextInt(totalWeight);
        int currentSum = 0;
        for (int i = 0; i < pityWeights.Length; i++)
        {
            currentSum += pityWeights[i];
            if (randomValue < currentSum)
            {
                return i;
            }
        }
        return Utils.Utils.NextInt(OptionIds.Length);
    }

    private static int[] CalculatePityWeights(int[] optionCounts, int totalUpgrades)
    {
        int[] weights = new int[OptionIds.Length];
        double idealCountPerOption = (double)totalUpgrades / OptionIds.Length;
        for (int i = 0; i < OptionIds.Length; i++)
        {
            double expectedCount = idealCountPerOption;
            int actualCount = optionCounts[i];
            int deficit = Math.Max(0, (int)Math.Ceiling(expectedCount - actualCount));
            int weight = BaseWeight;
            if (deficit > 0)
            {
                int pityBonus = deficit * PityMultiplier;
                if (EnableProgressivePity && deficit > 1)
                {
                    pityBonus = (int)(pityBonus * (1 + Math.Log(deficit) * 0.3));
                }
                weight += pityBonus;
            }
            weights[i] = Math.Max(weight, MinWeight);
        }
        return weights;
    }
}
