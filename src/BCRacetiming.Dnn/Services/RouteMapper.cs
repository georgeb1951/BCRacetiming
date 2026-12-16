using DotNetNuke.Web.Api;

namespace BCRacetiming.Dnn.Services
{
    /// <summary>Routes: /DesktopModules/BCRacetiming/API/{controller}/{action}</summary>
    public class RouteMapper : IServiceRouteMapper
    {
        public void RegisterRoutes(IMapRoute mapRouteManager)
        {
            mapRouteManager.MapHttpRoute("BCRacetiming", "default", "{controller}/{action}", new[] { "BCRacetiming.Dnn.Services" });
        }
    }
}
