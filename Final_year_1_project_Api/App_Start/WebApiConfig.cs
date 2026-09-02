using System.Web.Http;
using System.Web.Http.Cors;

namespace Final_year_1_project_Api
{
    public static class WebApiConfig
    {
        public static void Register(HttpConfiguration config)
        {
            // Permanent CORS Fix - Allow Everything
            var cors = new EnableCorsAttribute("*", "*", "*");
            config.EnableCors(cors);

            // Remove XML formatter - Force JSON only
            config.Formatters.Remove(config.Formatters.XmlFormatter);

            // Routes with Action Name
            config.MapHttpAttributeRoutes();

            config.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: "api/{controller}/{action}/{id}",
                defaults: new { id = RouteParameter.Optional }
            );
            
        }
    }
}