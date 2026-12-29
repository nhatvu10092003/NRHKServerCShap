// ============================================================================
// Tệp: SlotMachineService.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xử lý máy quay hũ 4x5 (SLOT_MACHINE): trừ thỏi vàng hoặc lượt quay
//            miễn phí, tạo lưới ký hiệu, tính đường thắng và trả thưởng thỏi vàng.
// ============================================================================

using System.Collections.Concurrent;
using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Network;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Game.Minigames;

public static class SlotMachineService
{
    private const int Rows = 4;
    private const int Cols = 5;
    private const int ScatterSymbol = 9642;
    private const int FreeSpinsPerTrigger = 5;
    private const int MaxFreeSpins = 99;

    private static readonly int[] SymbolPool = { 6467, 9424, 14, 15, 16, 17, 18, 19, 20, 9642 };
    private static readonly ConcurrentDictionary<int, int> FreeSpins = new();
    private static readonly object Sync = new();

    public static void Handle(Player player, Message message)
    {
        if (player is null || message is null || player.IsBot)
        {
            return;
        }
        try
        {
            var reader = message.Reader;
            if (reader.Available <= 0)
            {
                return;
            }
            byte action = reader.ReadByte();
            if (action == 0)
            {
                SendOpen(player);
                return;
            }
            if (action != 1)
            {
                return;
            }
            Spin(player);
        }
        catch (Exception ex)
        {
            Log.Error("SlotMachineService.Handle", ex);
        }
    }

    private static void SendOpen(Player player)
    {
        using var message = new Message(Command.SLOT_MACHINE);
        message.Writer.WriteByte(0);
        message.Writer.Flush();
        player.Service.SendMessage(message);
    }

    private static void Spin(Player player)
    {
        lock (Sync)
        {
            int freeBefore = FreeSpins.GetValueOrDefault(player.Id);
            bool usedFreeSpin = freeBefore > 0;
            if (!usedFreeSpin)
            {
                Item? goldBar = player.GetItemInBag(ItemNames.THOI_VANG);
                if (goldBar is null || goldBar.Quantity < 1)
                {
                    player.Service.SendThongBao("Không đủ thỏi vàng!");
                    return;
                }
                player.RemoveItem(goldBar.IndexUI, 1);
            }

            int[,] grid = new int[Rows, Cols];
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    grid[r, c] = SymbolPool[Utils.Utils.NextInt(SymbolPool.Length)];
                }
            }

            List<WinPath> wins = new();
            int reward = 0;
            foreach (int symbol in SymbolPool)
            {
                int consecutiveCols = CountConsecutiveColumns(grid, symbol);
                if (consecutiveCols < 3)
                {
                    continue;
                }
                int ways = 1;
                List<(byte Row, byte Col)> cells = new();
                for (int c = 0; c < consecutiveCols; c++)
                {
                    int countInCol = 0;
                    for (int r = 0; r < Rows; r++)
                    {
                        if (grid[r, c] == symbol)
                        {
                            countInCol++;
                            cells.Add(((byte)r, (byte)c));
                        }
                    }
                    ways *= countInCol;
                }
                reward += SymbolValue(symbol) * ways;
                wins.Add(new WinPath { Symbol = symbol, Cells = cells });
            }

            int scatterCount = 0;
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    if (grid[r, c] == ScatterSymbol)
                    {
                        scatterCount++;
                    }
                }
            }
            int newFreeSpins = scatterCount >= 3 ? FreeSpinsPerTrigger : 0;
            int freeRemaining = usedFreeSpin ? freeBefore - 1 : freeBefore;
            freeRemaining = Math.Min(MaxFreeSpins, freeRemaining + newFreeSpins);
            if (freeRemaining > 0)
            {
                FreeSpins[player.Id] = freeRemaining;
            }
            else
            {
                FreeSpins.TryRemove(player.Id, out _);
            }

            if (reward > 0)
            {
                player.AddItem(new Item((short)ItemNames.THOI_VANG) { Quantity = reward });
            }
            if (reward > 0 || usedFreeSpin || newFreeSpins > 0)
            {
                player.SaveData();
            }

            SendResult(player, grid, reward, wins, freeRemaining, newFreeSpins);
        }
    }

    private static int CountConsecutiveColumns(int[,] grid, int symbol)
    {
        int consecutive = 0;
        for (int c = 0; c < Cols; c++)
        {
            bool found = false;
            for (int r = 0; r < Rows; r++)
            {
                if (grid[r, c] == symbol)
                {
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                break;
            }
            consecutive++;
        }
        return consecutive;
    }

    private static int SymbolValue(int symbol)
    {
        return symbol switch
        {
            9642 => 10,
            6467 => 5,
            9424 => 5,
            _ => 2
        };
    }

    private static void SendResult(Player player, int[,] grid, int reward, List<WinPath> wins, int freeSpins, int newFreeSpins)
    {
        using var message = new Message(Command.SLOT_MACHINE);
        var writer = message.Writer;
        writer.WriteByte(1);
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Cols; c++)
            {
                writer.WriteShort((short)grid[r, c]);
            }
        }
        writer.WriteInt(reward);
        writer.WriteByte((byte)wins.Count);
        foreach (WinPath win in wins)
        {
            writer.WriteShort((short)win.Symbol);
            writer.WriteByte((byte)win.Cells.Count);
            foreach ((byte row, byte col) in win.Cells)
            {
                writer.WriteByte(row);
                writer.WriteByte(col);
            }
        }
        writer.WriteByte((byte)freeSpins);
        writer.WriteByte((byte)newFreeSpins);
        writer.Flush();
        player.Service.SendMessage(message);
    }

    private sealed class WinPath
    {
        public int Symbol { get; init; }
        public List<(byte Row, byte Col)> Cells { get; init; } = new();
    }
}
