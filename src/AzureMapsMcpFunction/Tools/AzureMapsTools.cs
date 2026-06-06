using System.Text.Json;
using System.Text.Json.Serialization;
using AzureMapsMcpFunction.Models;
using AzureMapsMcpFunction.Resources;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Extensions.Mcp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AzureMapsMcpFunction.Tools;

/// <summary>Azure Functions hosting the Azure Maps MCP tools.</summary>
public class AzureMapsTools(ILogger<AzureMapsTools> logger, IConfiguration configuration, AzureMapsHtmlResource htmlResource)
{
    // Default center: Paris, France
    private const double DefaultCenterLat = 48.8566;
    private const double DefaultCenterLon = 2.3522;
    private const int DefaultZoom = 13;

    private static readonly IReadOnlyList<MapPoint> MockPoints =
    [
        new("Eiffel Tower",       48.8584,  2.2945, "Iconic iron lattice tower on the Champ de Mars"),
        new("Louvre Museum",      48.8606,  2.3376, "World's largest art museum and historic monument"),
        new("Notre-Dame",         48.8530,  2.3499, "Medieval Catholic cathedral on the Île de la Cité"),
        new("Arc de Triomphe",    48.8738,  2.2950, "Monumental arch honouring those who fought for France"),
        new("Sacré-Cœur",         48.8867,  2.3431, "Roman Catholic minor basilica atop the Butte Montmartre"),
        new("Musée d'Orsay",      48.8600,  2.3266, "Museum housed in a former railway station on the Seine"),
    ];

    private const string ToolMetadata = """
        {
            "ui/resourceUri": "ui://azure-maps/index.html",
            "ui": {
                "resourceUri": "ui://azure-maps/index.html"
            }
        }
        """;

    private const string ResourceMetadata = """
        {
            "ui": {
                "prefersBorder": true,
                "csp": {
                    "resourceDomains": [
                        "https://atlas.microsoft.com",
                        "https://*.atlas.microsoft.com"
                    ]
                }
            }
        }
        """;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    private string ApiKey => configuration["AzureMaps:ApiKey"] is { Length: > 0 } key
        ? key
        : throw new InvalidOperationException(
            "Azure Maps API key is not configured. " +
            "Set the 'AzureMaps__ApiKey' environment variable (or 'AzureMaps:ApiKey' in local settings).");

    /// <summary>Returns mock geographic points of interest around Paris as JSON.</summary>
    [Function(nameof(GetMapPoints))]
    public string GetMapPoints(
        [McpToolTrigger("get_map_points",
            "Returns a list of mock geographic points of interest around Paris, France.")]
        ToolInvocationContext context)
    {
        logger.LogInformation("get_map_points invoked");
        return JsonSerializer.Serialize(MockPoints, JsonOptions);
    }

    /// <summary>
    /// Builds an Azure Maps Render Static REST API URL for a road map with pushpins.
    /// Docs: https://learn.microsoft.com/rest/api/maps/render/get-map-static-image
    /// </summary>
    [Function(nameof(GetAzureMapUrl))]
    public string GetAzureMapUrl(
        [McpToolTrigger("get_azure_map_url",
            "Returns an Azure Maps static REST API URL for a road-map image with pushpins " +
            "for the mock Paris points of interest.")]
        ToolInvocationContext context)
    {
        logger.LogInformation("get_azure_map_url invoked");

        double centerLat = DefaultCenterLat;
        double centerLon = DefaultCenterLon;
        int zoom = DefaultZoom;

        if (context.Arguments != null)
        {
            if (context.Arguments.TryGetValue("centerLat", out var latArg) &&
                double.TryParse(latArg?.ToString(), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var parsedLat))
                centerLat = parsedLat;

            if (context.Arguments.TryGetValue("centerLon", out var lonArg) &&
                double.TryParse(lonArg?.ToString(), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var parsedLon))
                centerLon = parsedLon;

            if (context.Arguments.TryGetValue("zoom", out var zoomArg) &&
                int.TryParse(zoomArg?.ToString(), out var parsedZoom))
                zoom = Math.Clamp(parsedZoom, 0, 20);
        }

        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var pinLocations = string.Join("|",
            MockPoints.Select(p =>
                $"{p.Longitude.ToString("F4", inv)} {p.Latitude.ToString("F4", inv)}"));
        var pins = Uri.EscapeDataString($"default|sc1|{pinLocations}");

        return "https://atlas.microsoft.com/map/static?" +
               "api-version=2024-04-01" +
               $"&center={centerLon.ToString("F4", inv)},{centerLat.ToString("F4", inv)}" +
               $"&zoom={zoom}" +
               "&width=800&height=600" +
               "&tilesetId=microsoft.base.road" +
               $"&pins={pins}" +
               $"&subscription-key={ApiKey}";
    }

    /// <summary>
    /// Serves the Azure Maps interactive view HTML for MCP Apps-compatible hosts.
    /// The view receives the tool result (JSON with apiKey + POIs) via the MCP Apps
    /// postMessage protocol and renders the Azure Maps Web SDK control inside a sandboxed iFrame.
    /// </summary>
    [Function(nameof(GetAzureMapView))]
    public string GetAzureMapView(
        [McpResourceTrigger(
            "ui://azure-maps/index.html",
            "Azure Maps View",
            MimeType = "text/html;profile=mcp-app",
            Description = "Interactive Azure Maps Web SDK control with Paris points of interest")]
        [McpMetadata(ResourceMetadata)]
            ResourceInvocationContext context)
    {
        logger.LogInformation("azure-maps view resource requested");
        return htmlResource.GenerateHtml();
    }

    /// <summary>
    /// Returns a JSON payload with the Azure Maps API key and POI data for the MCP App
    /// view (<c>assets/azure-maps-view.html</c>) to render an interactive map.
    /// MCP-Apps-compatible hosts display this data inside the sandboxed iframe view;
    /// non-MCP-Apps hosts receive the JSON directly.
    /// </summary>
    [Function(nameof(GetAzureMapHtml))]
    public string GetAzureMapHtml(
        [McpToolTrigger("get_azure_map_html",
            "Renders an interactive Azure Maps Web SDK v3 control with pushpins for the mock " +
            "Paris points of interest. In MCP Apps-compatible hosts the map appears inline " +
            "in the chat; other hosts receive the map data as JSON.")]
        [McpMetadata(ToolMetadata)]
        ToolInvocationContext context)
    {
        logger.LogInformation("get_azure_map_html invoked");

        // Return structured data for the MCP App view (assets/azure-maps-view.html).
        // The view reads apiKey and points via the MCP Apps ontoolresult callback and
        // initialises the Azure Maps JS SDK control inside the sandboxed iFrame.
        var payload = new
        {
            apiKey = ApiKey,
            center = new { lat = DefaultCenterLat, lon = DefaultCenterLon },
            zoom = DefaultZoom,
            points = MockPoints.Select(p => new
            {
                name        = p.Name,
                lat         = p.Latitude,
                lon         = p.Longitude,
                description = p.Description,
            }),
        };

        return JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            WriteIndented       = false,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        });
    }
}
