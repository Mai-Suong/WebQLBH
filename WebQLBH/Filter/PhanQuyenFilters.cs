using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace WebQLBH.Models
{
    public class PhanQuyenActionFilter : IActionFilter
    {
        private static readonly Dictionary<string, string> ControllerModuleMap = new(StringComparer.OrdinalIgnoreCase)
        {
            ["SanPhams"] = "SanPham",
            ["LoaiSPs"] = "LoaiSP",
            ["NhomSPs"] = "NhomSP",
            ["DonViTinhs"] = "DonViTinh",
            ["DonBHs"] = "DonBH",
            ["CTBHs"] = "CTBH",
            ["DonMHs"] = "DonMH",
            ["CTMHs"] = "CTMH",
            ["KhachHangs"] = "KhachHang",
            ["NhanViens"] = "NhanVien",
            ["NhaCCs"] = "NhaCC",
            ["PhongBans"] = "PhongBan",
            ["Quyens"] = "Quyen",
            ["PhanQuyens"] = "PhanQuyen",
            ["Tinhs"] = "Tinh",
            ["XaPhuongs"] = "XaPhuong"
        };

        public void OnActionExecuting(ActionExecutingContext context)
        {
            var controllerName = context.RouteData.Values["controller"]?.ToString() ?? "";
            var actionName = context.RouteData.Values["action"]?.ToString() ?? "";

            if (controllerName.Equals("Home", StringComparison.OrdinalIgnoreCase)
                || controllerName.Equals("Account", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (controllerName.Equals("SanPhams", StringComparison.OrdinalIgnoreCase)
                && actionName.Equals("Details", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (!ControllerModuleMap.TryGetValue(controllerName, out var module))
            {
                return;
            }

            var session = context.HttpContext.Session;

            if (!PermissionHelper.IsStaff(session))
            {
                context.Result = new RedirectToActionResult("Login", "Account", null);
                return;
            }

            if (!PermissionHelper.CanView(session, module))
            {
                if (context.Controller is Controller c1)
                {
                    c1.TempData["Error"] = "Phòng ban của bạn không có quyền truy cập chức năng này!";
                }
                context.Result = new RedirectToActionResult("Dashboard", "Account", null);
                return;
            }

            if (actionName.Equals("Create", StringComparison.OrdinalIgnoreCase)
                || actionName.Equals("Edit", StringComparison.OrdinalIgnoreCase))
            {
                if (!PermissionHelper.CanCreateOrEdit(session, module))
                {
                    if (context.Controller is Controller c2)
                    {
                        c2.TempData["Error"] = "Bạn chỉ có quyền xem dữ liệu ở mục này (không được Thêm/Sửa)!";
                    }
                    context.Result = new RedirectToActionResult("Index", controllerName, null);
                    return;
                }
            }

            if (actionName.Equals("Delete", StringComparison.OrdinalIgnoreCase)
                || actionName.Equals("DeleteConfirmed", StringComparison.OrdinalIgnoreCase))
            {
                if (!PermissionHelper.CanDeleteDirect(session, module))
                {
                    if (context.Controller is Controller c3)
                    {
                        c3.TempData["Error"] = "Bạn không có quyền xóa dữ liệu này theo quy định phân quyền!";
                    }
                    context.Result = new RedirectToActionResult("Index", controllerName, null);
                    return;
                }
            }
        }

        public void OnActionExecuted(ActionExecutedContext context) { }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class KiemTraQuyenAttribute : ActionFilterAttribute
    {
        public string Module { get; set; } = "";
        public string ActionType { get; set; } = "View";

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var session = context.HttpContext.Session;
            if (!PermissionHelper.IsStaff(session))
            {
                context.Result = new RedirectToActionResult("Login", "Account", null);
                return;
            }

            if (!string.IsNullOrEmpty(Module))
            {
                bool allowed = ActionType switch
                {
                    "CreateOrEdit" => PermissionHelper.CanCreateOrEdit(session, Module),
                    "Delete" => PermissionHelper.CanDeleteDirect(session, Module),
                    _ => PermissionHelper.CanView(session, Module)
                };

                if (!allowed)
                {
                    if (context.Controller is Controller ctrl)
                    {
                        ctrl.TempData["Error"] = "Bạn không có quyền thực hiện thao tác này!";
                    }
                    context.Result = new RedirectToActionResult("Dashboard", "Account", null);
                }
            }
        }
    }
}