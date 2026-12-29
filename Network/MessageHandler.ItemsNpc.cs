// ============================================================================
// Tệp: MessageHandler.ItemsNpc.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Điều phối các lệnh mạng về NPC, menu hội thoại, cửa hàng, vật phẩm,
//            cây đậu thần và menu người chơi tới các dịch vụ nghiệp vụ tương ứng.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Npcs;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Shops;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Network;

public sealed partial class MessageHandler
{
    public bool HandleItemsNpcCommand(Message message, byte command)
    {
        if (!IsItemsNpcCommand(command))
        {
            return false;
        }
        if (message is null || _session.User is null)
        {
            return true;
        }
        Player? player = _player ?? _session.Player;
        if (player is null)
        {
            return true;
        }
        try
        {
            FastDataInputStream reader = message.Reader;
            switch (command)
            {
                case Command.OPEN_UI_MENU:
                    if (player.Zone is not null)
                    {
                        short npcId = reader.ReadShort();
                        NpcMenuService.OpenUIMenu(player, npcId);
                    }
                    break;
                case Command.MENU:
                    if (player.Zone is not null && reader.Available >= 3)
                    {
                        byte npcId = reader.ReadByte();
                        int menuId = reader.ReadUnsignedByte();
                        reader.ReadUnsignedByte();
                        NpcMenuService.Menu(player, npcId, menuId);
                    }
                    break;
                case Command.OPEN_UI_CONFIRM:
                    if (player.Zone is not null && reader.Available >= 3)
                    {
                        short npcId = reader.ReadShort();
                        int select = reader.ReadByte();
                        NpcMenuService.ConfirmMenu(player, npcId, select);
                    }
                    break;
                case Command.USE_ITEM:
                    if (player.Zone is not null)
                    {
                        ItemUseService.UseItemMessage(player, message);
                    }
                    break;
                case Command.ITEM_BUY:
                    if (player.Zone is not null)
                    {
                        ShopService.BuyItemMessage(player, message);
                    }
                    break;
                case Command.ITEM_SALE:
                    if (player.Zone is not null)
                    {
                        ShopService.SaleItem(player, message);
                    }
                    break;
                case Command.MAGIC_TREE:
                    if (player.Zone is not null && reader.Available >= 1)
                    {
                        byte action = reader.ReadByte();
                        NpcMenuService.MagicTreeMessage(player, action);
                    }
                    break;
                case Command.PLAYER_MENU:
                    if (player.Zone is not null && reader.Available >= 4)
                    {
                        int targetId = reader.ReadInt();
                        Player? target = player.Zone.FindCharById(targetId);
                        if (target is not null && !ReferenceEquals(target, player))
                        {
                            player.Service.ViewInfoPlayer(target);
                        }
                    }
                    break;
                case Command.REQUEST_ITEM_PLAYER:
                    if (player.Zone is not null && reader.Available >= 5)
                    {
                        int targetId = reader.ReadInt();
                        byte slot = reader.ReadByte();
                        Player? target = player.Zone.FindCharById(targetId);
                        if (target is not null && target != player && target.ItemBody is not null && slot < target.ItemBody.Length)
                        {
                            Item? item = target.ItemBody[slot];
                            if (item is not null && !item.IsNull())
                            {
                                player.Service.SendItemPlayer(slot, item);
                            }
                        }
                    }
                    break;
            }
            return true;
        }
        catch (EndOfStreamException)
        {
            return true;
        }
        catch (Exception ex)
        {
            Log.Error("MessageHandler.HandleItemsNpcCommand", ex);
            return true;
        }
    }

    private static bool IsItemsNpcCommand(byte command)
    {
        switch (command)
        {
            case Command.OPEN_UI_MENU:
            case Command.MENU:
            case Command.OPEN_UI_CONFIRM:
            case Command.USE_ITEM:
            case Command.ITEM_BUY:
            case Command.ITEM_SALE:
            case Command.MAGIC_TREE:
            case Command.PLAYER_MENU:
            case Command.REQUEST_ITEM_PLAYER:
                return true;
            default:
                return false;
        }
    }
}
