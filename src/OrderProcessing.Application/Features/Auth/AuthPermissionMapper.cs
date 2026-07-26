using OrderProcessing.Application.Constants;
using OrderProcessing.Domain.Enums;

namespace OrderProcessing.Application.Features.Auth;

internal static class AuthPermissionMapper
{
    internal static string[] GetPermissions(UserRole role) => role switch
    {
        UserRole.Admin => [Permissions.InventoryManage, Permissions.PaymentsRefund, Permissions.OrdersManage],
        UserRole.WarehouseManager => [Permissions.InventoryManage],
        UserRole.SupportAgent => [Permissions.PaymentsRefund, Permissions.OrdersManage],
        _ => []
    };
}
