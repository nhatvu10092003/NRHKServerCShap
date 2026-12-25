// ============================================================================
// Tệp: KeoBuaBaoService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Trò chơi kéo búa bao với NPC: chọn mức cược bằng thỏi vàng, đặt
//            cược, quay kết quả sau 3 giây và trả thưởng theo tỉ lệ.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Minigames;

/// <summary>Nghiệp vụ trò chơi kéo búa bao.</summary>
public static class KeoBuaBaoService
{
    public const byte Keo = 1;
    public const byte Bua = 2;
    public const byte Bao = 3;

    private const int MenuStart = 1118;
    private const int MenuBet5 = 1119;
    private const int MenuBet10 = 1120;
    private const int MenuBet50 = 1121;
    private const int MenuBet100 = 1122;
    private const int MenuChooseKeo = 1123;
    private const int MenuChooseBua = 1124;
    private const int MenuChooseBao = 1125;
    private const int MenuChangeBet = 1126;

    private const short NpcAvatar = 3049;
    private const short GoldBarId = 457;

    private const string DarkBold = "|0|";
    private const string GreenBold = "|1|";

    /// <summary>Mở hộp thoại kéo búa bao hoặc bảng chọn mức cược.</summary>
    public static void Start(Player player)
    {
        if (player is null)
        {
            return;
        }
        if (player.MucCuoc == -1)
        {
            ShowMucCuoc(player);
            return;
        }
        string text = GreenBold;
        if (player.LastPlayerSelect != -1)
        {
            text += GetResultText(player.LastServerSelect, player.LastPlayerSelect);
        }
        text += $"Mức cược :{player.MucCuoc} thỏi vàng\n";
        text += "Hãy chọn Kéo,Búa hoặc Bao\n";
        player.Menus.Clear();
        player.Menus.Add(new MenuEntry(MenuChooseKeo, "Kéo", null));
        player.Menus.Add(new MenuEntry(MenuChooseBua, "Búa", null));
        player.Menus.Add(new MenuEntry(MenuChooseBao, "Bao", null));
        player.Menus.Add(new MenuEntry(MenuChangeBet, "Đổi mức cược", null));
        player.Service.SendOpenUIConfirm((short)NpcNames.CON_MEO, text, NpcAvatar,
            player.Menus.Select(m => m.Title).ToArray());
    }

    /// <summary>Mở bảng chọn mức cược thỏi vàng.</summary>
    public static void ShowMucCuoc(Player player)
    {
        if (player is null)
        {
            return;
        }
        player.Menus.Clear();
        player.Menus.Add(new MenuEntry(MenuBet5, "5 thỏi vàng", null));
        player.Menus.Add(new MenuEntry(MenuBet10, "10 thỏi vàng", null));
        player.Menus.Add(new MenuEntry(MenuBet50, "50 thỏi vàng", null));
        player.Menus.Add(new MenuEntry(MenuBet100, "100 thỏi vàng", null));
        player.Service.SendOpenUIConfirm((short)NpcNames.CON_MEO, "Hãy chọn mức cược", NpcAvatar,
            player.Menus.Select(m => m.Title).ToArray());
    }

    private static string ChoiceName(int select) => select switch
    {
        Keo => "Kéo",
        Bua => "Búa",
        Bao => "Bao",
        _ => string.Empty
    };

    private static string GetResultText(int serverSelect, int playerSelect)
    {
        string playerChoice = ChoiceName(playerSelect);
        string serverChoice = ChoiceName(serverSelect);
        string result;
        if (playerSelect == serverSelect)
        {
            result = "Hòa";
        }
        else if ((playerSelect == Keo && serverSelect == Bao) ||
                 (playerSelect == Bua && serverSelect == Keo) ||
                 (playerSelect == Bao && serverSelect == Bua))
        {
            result = "Bạn thắng";
        }
        else
        {
            result = "Bạn thua";
        }
        return $"Bạn ra cái <{playerChoice}>\n Tôi ra cái <{serverChoice}>\n{DarkBold}Kết quả: {result}\n";
    }

    /// <summary>Bắt đầu một ván kéo búa bao với lựa chọn của người chơi.</summary>
    public static void StartGame(int bet, Player player, byte playerSelect)
    {
        if (player is null || bet < 0 || bet > 1000 || playerSelect <= 0 || playerSelect > 3)
        {
            return;
        }
        if ((player.Session?.User?.Activated ?? 0) != 1)
        {
            player.Service.SendThongBao("Bạn cần kích hoạt tài khoản để sử dụng tính năng này");
            return;
        }
        Item? goldBar = player.GetItemInBag(GoldBarId);
        if (goldBar is null || goldBar.Quantity < bet)
        {
            player.Service.SendThongBao("Bạn không đủ thỏi vàng để chơi");
            return;
        }
        player.RemoveItem(goldBar.IndexUI, bet);

        double rand = Utils.Utils.Rand.NextDouble() * 100;
        int result;
        if (rand < 60)
        {
            result = -1;
        }
        else if (rand < 80)
        {
            result = 0;
        }
        else
        {
            result = 1;
        }

        byte botSelect;
        if (result == 0)
        {
            botSelect = playerSelect;
        }
        else if (result == 1)
        {
            botSelect = playerSelect switch
            {
                Keo => Bao,
                Bua => Keo,
                _ => Bua
            };
        }
        else
        {
            botSelect = playerSelect switch
            {
                Keo => Bua,
                Bua => Bao,
                _ => Keo
            };
        }

        player.Service.SendThongBao("Bạn hãy chờ 1 chút để ra kết quả");
        player.LastServerSelect = botSelect;
        player.LastPlayerSelect = playerSelect;

        Utils.Utils.SetTimeout(() =>
        {
            switch (result)
            {
                case 1:
                {
                    var reward = new Item(GoldBarId) { Quantity = bet * 2 };
                    player.AddItem(reward);
                    player.Service.SendThongBao($"Chúc mừng! Bạn đã thắng {bet * 2} thỏi vàng!");
                    break;
                }
                case 0:
                {
                    var refund = new Item(GoldBarId) { Quantity = bet };
                    player.AddItem(refund);
                    player.Service.SendThongBao($"Hòa! Bạn nhận lại {bet} thỏi vàng!");
                    break;
                }
                default:
                    player.Service.SendThongBao("Rất tiếc, bạn đã thua!");
                    break;
            }
            Start(player);
        }, 3000);
    }

    /// <summary>Xử lý các khóa menu của trò chơi kéo búa bao.</summary>
    public static bool HandleMenu(Player player, int key)
    {
        if (player is null)
        {
            return false;
        }
        switch (key)
        {
            case MenuStart:
                Start(player);
                return true;
            case MenuBet5:
                SetBet(player, 5);
                return true;
            case MenuBet10:
                SetBet(player, 10);
                return true;
            case MenuBet50:
                SetBet(player, 50);
                return true;
            case MenuBet100:
                SetBet(player, 100);
                return true;
            case MenuChooseKeo:
                StartGame(player.MucCuoc, player, Keo);
                return true;
            case MenuChooseBua:
                StartGame(player.MucCuoc, player, Bua);
                return true;
            case MenuChooseBao:
                StartGame(player.MucCuoc, player, Bao);
                return true;
            case MenuChangeBet:
                ShowMucCuoc(player);
                return true;
            default:
                return false;
        }
    }

    private static void SetBet(Player player, int bet)
    {
        player.MucCuoc = bet;
        player.Service.SendThongBao($"Đã đổi mức cược là {bet} thỏi vàng");
        Start(player);
    }
}
