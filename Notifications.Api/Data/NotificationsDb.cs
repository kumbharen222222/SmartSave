using Microsoft.EntityFrameworkCore;
using Notifications.Api.Models;

namespace Notifications.Api.Data;

public sealed class NotificationsDb(DbContextOptions<NotificationsDb> options) : DbContext(options)
{
    public DbSet<Notification> Notifications => Set<Notification>();
}
