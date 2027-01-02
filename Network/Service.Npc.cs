// ============================================================================
// Tệp: Service.Npc.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Xây dựng và gửi các gói tin NPC: menu, hội thoại, cửa hàng, nhiệm vụ
//            và menu người chơi.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.Shops;
using NgocRongHoanKy.Game.Tasks;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Network;

public sealed partial class Service
{
    /// <summary>Gửi danh sách menu NPC (OPEN_UI_MENU), mỗi mục chỉ gồm tiêu đề.</summary>
    public void OpenUIMenu(IReadOnlyList<MenuEntry> menus)
    {
        using var message = new Message(Command.OPEN_UI_MENU);
        foreach (var menu in menus)
        {
            message.Writer.WriteUTF(menu.Title ?? string.Empty);
        }
        message.Writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi danh sách menu NPC kiểu mới (OPEN_UI_NEWMENU).</summary>
    public void OpenUINewMenu(IReadOnlyList<MenuEntry> menus)
    {
        using var message = new Message(Command.OPEN_UI_NEWMENU);
        foreach (var menu in menus)
        {
            message.Writer.WriteUTF(menu.Title ?? string.Empty);
        }
        message.Writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi nhiệm vụ hiện tại cho máy khách (TASK_GET) theo đúng cấu trúc gốc.</summary>
    public void SendTask()
    {
        var player = _player;
        if (player is null)
        {
            return;
        }
        TaskState state = player.TaskMain ?? new TaskState();
        TaskTemplate? template = TaskService.GetTemplate(state.Id);
        int gender = player.Gender;
        using var message = new Message(Command.TASK_GET);
        var writer = message.Writer;
        writer.WriteShort((short)state.Id);
        writer.WriteByte((byte)state.Index);
        writer.WriteUTF(TaskService.GetName(template, gender));
        writer.WriteUTF(TaskService.GetDetail(template, gender));
        string[] subNames = TaskService.GetSubNames(template, gender);
        int[] npcs = TaskService.GetNpcs(template, gender);
        int[] maps = TaskService.GetMaps(template, gender);
        string[] contents = TaskService.GetContents(template, gender);
        int[] counts = template?.Counts ?? Array.Empty<int>();
        int count = subNames.Length;
        writer.WriteByte((byte)count);
        for (int i = 0; i < count; i++)
        {
            writer.WriteUTF(subNames[i] ?? string.Empty);
            writer.WriteByte((byte)(i < npcs.Length ? npcs[i] : -1));
            writer.WriteShort((short)(i < maps.Length ? maps[i] : -1));
            writer.WriteUTF(i < contents.Length ? contents[i] ?? string.Empty : string.Empty);
        }
        writer.WriteShort((short)state.Count);
        for (int i = 0; i < count; i++)
        {
            writer.WriteShort((short)(i < counts.Length ? counts[i] : -1));
        }
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Thông báo máy khách chuyển sang bước nhiệm vụ kế tiếp (TASK_NEXT).</summary>
    public void TaskNext()
    {
        using var message = new Message(Command.TASK_NEXT);
        SendMessage(message);
    }

    /// <summary>Gửi số lượng tiến độ nhiệm vụ hiện tại (TASK_UPDATE).</summary>
    public void UpdateTaskCount()
    {
        var player = _player;
        if (player is null)
        {
            return;
        }
        using var message = new Message(Command.TASK_UPDATE);
        message.Writer.WriteShort((short)(player.TaskMain?.Count ?? 0));
        message.Writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi thông tin cửa hàng cho máy khách (SHOP).</summary>
    public void ViewShop(Shop shop, Player player)
    {
        if (shop is null || player is null)
        {
            return;
        }
        using var message = new Message(Command.SHOP);
        var writer = message.Writer;
        writer.WriteByte(shop.TypeShop);
        writer.WriteBoolean(shop.CanBuyMore);
        writer.WriteByte(shop.Tabs.Count);
        int mul = 1;
        if (shop.NpcId == 2001)
        {
            mul = 4;
        }
        else if (shop.NpcId == 2002)
        {
            mul = 100;
        }
        long now = JavaTime.CurrentTimeMillis();
        foreach (var tab in shop.Tabs)
        {
            writer.WriteUTF(tab.Name ?? string.Empty);
            List<ShopItem> items = tab.GetListItems(player);
            writer.WriteByte(items.Count);
            foreach (var item in items)
            {
                ItemTemplate template = item.Template;
                if (template is null)
                {
                    continue;
                }
                writer.WriteShort(template.Id);
                if (shop.TypeShop == 0)
                {
                    writer.WriteLong(item.BuyGold * mul);
                    writer.WriteInt((int)(item.BuyGem * mul));
                }
                if (shop.TypeShop == 1)
                {
                    writer.WriteLong(item.PowerRequire);
                }
                if (shop.TypeShop == 3)
                {
                    writer.WriteShort(item.IconSpec);
                    writer.WriteInt(item.BuySpec);
                }
                if (shop.TypeShop == 4)
                {
                    writer.WriteUTF(item.Reason ?? string.Empty);
                }
                if (template.Type == 13)
                {
                    Amulet? amulet = player.GetAmulet(template.Id);
                    int optionId;
                    int optionParam;
                    if (amulet is not null)
                    {
                        long remainMs = amulet.Expires - now;
                        long minutes = remainMs > 0 ? remainMs / 1000 / 60 : 0;
                        long hours = minutes / 60;
                        long days = hours / 24;
                        if (days > 0)
                        {
                            optionId = 63;
                            optionParam = (int)days;
                        }
                        else if (hours > 0)
                        {
                            optionId = 64;
                            optionParam = (int)hours;
                        }
                        else
                        {
                            optionId = 65;
                            optionParam = (int)minutes;
                        }
                    }
                    else
                    {
                        optionId = 66;
                        optionParam = 0;
                    }
                    writer.WriteByte(1);
                    writer.WriteShort(optionId);
                    writer.WriteInt(optionParam);
                }
                else
                {
                    IReadOnlyList<ItemOption> options = item.Options.Count > 0
                        ? item.Options
                        : new[] { new ItemOption(73, 0) };
                    writer.WriteByte(options.Count);
                    foreach (var option in options)
                    {
                        var formatted = option.Clone();
                        writer.WriteShort(formatted.Id);
                        writer.WriteInt(formatted.FormatParam());
                    }
                }
                writer.WriteBoolean(item.IsNew);
                writer.WriteBoolean(item.IsPreview);
                if (item.IsPreview)
                {
                    short head = player.Head;
                    short body = 1;
                    short leg = -1;
                    short bag = player.Bag;
                    byte gender = player.Gender;
                    if (gender == 0)
                    {
                        body = 57;
                        leg = 58;
                    }
                    else if (gender == 1)
                    {
                        body = 59;
                        leg = 60;
                    }
                    else if (gender == 2)
                    {
                        body = 57;
                        leg = 58;
                    }
                    if (player.ItemBody[0] is not null)
                    {
                        body = player.ItemBody[0]!.Template.Part;
                    }
                    if (player.ItemBody[1] is not null)
                    {
                        leg = player.ItemBody[1]!.Template.Part;
                    }
                    if (template.Type == 5)
                    {
                        head = template.Part;
                        if (head == -1)
                        {
                            head = (short)template.Head;
                            body = (short)template.Body;
                            leg = (short)template.Leg;
                        }
                    }
                    if (template.Type == 0)
                    {
                        body = template.Part;
                    }
                    if (template.Type == 1)
                    {
                        leg = template.Part;
                    }
                    writer.WriteShort(head);
                    writer.WriteShort(body);
                    writer.WriteShort(leg);
                    writer.WriteShort(bag);
                }
            }
        }
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi thông tin người chơi khi mở menu người chơi (PLAYER_MENU).</summary>
    public void ViewInfoPlayer(Player target)
    {
        if (target is null)
        {
            return;
        }
        target.Info.ApplyCharLevelPercent(ServerData.Current?.Powers ?? new List<long>());
        using var message = new Message(Command.PLAYER_MENU);
        var writer = message.Writer;
        writer.WriteInt(target.Id);
        writer.WriteLong(target.Info.Power);
        string levelText = $"{target.Info.Level}+{target.Info.LevelPercent / 100}.{target.Info.LevelPercent % 100}%";
        writer.WriteUTF(levelText);
        writer.Flush();
        SendMessage(message);
    }

    /// <summary>Gửi danh sách hành động trong menu người chơi (GET_PLAYER_MENU).</summary>
    public void AddMenuPlayer(params (string Caption, string Caption2)[] menus)
    {
        using var message = MessageSubCommand(Command.GET_PLAYER_MENU);
        if (message is null)
        {
            return;
        }
        var writer = message.Writer;
        writer.WriteByte(menus.Length);
        for (int i = 0; i < menus.Length; i++)
        {
            writer.WriteUTF(menus[i].Caption ?? string.Empty);
            writer.WriteUTF(menus[i].Caption2 ?? string.Empty);
            writer.WriteShort(i);
        }
        writer.Flush();
        SendMessage(message);
    }
}
