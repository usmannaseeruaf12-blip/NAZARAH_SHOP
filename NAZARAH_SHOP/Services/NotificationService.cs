using Microsoft.EntityFrameworkCore;
using NAZARAH_SHOP.Data;
using NAZARAH_SHOP.Models;

namespace NAZARAH_SHOP.Services;

public interface INotificationService
{
    Task CreateCustomerNotificationAsync(
        int userId,
        string type,
        string title,
        string message,
        string? targetUrl = null,
        string? orderNumber = null);

    Task CreateAdminNotificationAsync(
        string type,
        string title,
        string message,
        string? targetUrl = null,
        string? orderNumber = null);

    Task<(int unreadCount, List<Notification> items)> GetUserNotificationsAsync(int? userId, bool isAdmin, int take = 12);
    Task MarkReadAsync(int id, int? userId, bool isAdmin);
    Task MarkAllReadAsync(int? userId, bool isAdmin);
}

public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _db;

    public NotificationService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task CreateCustomerNotificationAsync(
        int userId,
        string type,
        string title,
        string message,
        string? targetUrl = null,
        string? orderNumber = null)
    {
        var notif = new Notification
        {
            UserId = userId,
            ForAdmin = false,
            Type = type,
            Title = title,
            Message = message,
            TargetUrl = targetUrl,
            OrderNumber = orderNumber,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
        _db.Notifications.Add(notif);
        await _db.SaveChangesAsync();
    }

    public async Task CreateAdminNotificationAsync(
        string type,
        string title,
        string message,
        string? targetUrl = null,
        string? orderNumber = null)
    {
        var notif = new Notification
        {
            UserId = null,
            ForAdmin = true,
            Type = type,
            Title = title,
            Message = message,
            TargetUrl = targetUrl,
            OrderNumber = orderNumber,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
        _db.Notifications.Add(notif);
        await _db.SaveChangesAsync();
    }

    public async Task<(int unreadCount, List<Notification> items)> GetUserNotificationsAsync(int? userId, bool isAdmin, int take = 12)
    {
        if (!userId.HasValue)
        {
            return (0, new List<Notification>());
        }

        IQueryable<Notification> query = isAdmin
            ? _db.Notifications.Where(n => n.ForAdmin || n.UserId == userId.Value)
            : _db.Notifications.Where(n => !n.ForAdmin && n.UserId == userId.Value);

        var unreadCount = await query.CountAsync(n => !n.IsRead);
        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.Id)
            .Take(take)
            .ToListAsync();

        return (unreadCount, items);
    }

    public async Task MarkReadAsync(int id, int? userId, bool isAdmin)
    {
        if (!userId.HasValue) return;

        var notif = await _db.Notifications.FirstOrDefaultAsync(n =>
            n.Id == id && (isAdmin ? (n.ForAdmin || n.UserId == userId.Value) : (!n.ForAdmin && n.UserId == userId.Value)));

        if (notif != null && !notif.IsRead)
        {
            notif.IsRead = true;
            await _db.SaveChangesAsync();
        }
    }

    public async Task MarkAllReadAsync(int? userId, bool isAdmin)
    {
        if (!userId.HasValue) return;

        var unread = await _db.Notifications.Where(n =>
            !n.IsRead && (isAdmin ? (n.ForAdmin || n.UserId == userId.Value) : (!n.ForAdmin && n.UserId == userId.Value)))
            .ToListAsync();

        if (unread.Count > 0)
        {
            foreach (var n in unread)
            {
                n.IsRead = true;
            }
            await _db.SaveChangesAsync();
        }
    }
}