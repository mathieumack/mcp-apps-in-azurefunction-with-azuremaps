using System.Text.Json;
using Microsoft.Extensions.Configuration;
using AzureMapsMcpFunction.Models;

namespace AzureMapsMcpFunction.Resources;

/// <summary>
/// Generates self-contained interactive Azure Maps HTML served as an MCP Apps UI resource.
/// Uses pure-JS slippy-map with Azure Maps Tile REST API (img-src) — no external scripts,
/// fully compatible with the sandbox iframe CSP in CopilotKit MCPAppsActivityRenderer.
/// </summary>
public sealed class AzureMapsHtmlResource
{
    public const string ResourceUri = "ui://azure-maps/index.html";
    public const string MimeType = "text/html;profile=mcp-app";
    public const string ResourceName = "Azure Maps - Paris Points of Interest";
    public const string ResourceDescription =
        "Interactive Azure Maps tile map with Paris points of interest rendered inline by MCP Apps-compatible hosts.";

    private const double DefaultCenterLat = 48.8566;
    private const double DefaultCenterLon = 2.3522;
    private const int DefaultZoom = 13;

    private readonly string _apiKey;

    private static readonly IReadOnlyList<MapPoint> MockPoints =
    [
        new("Eiffel Tower",    48.8584, 2.2945, "Iconic iron lattice tower on the Champ de Mars"),
        new("Louvre Museum",   48.8606, 2.3376, "World's largest art museum and historic monument"),
        new("Notre-Dame",      48.8530, 2.3499, "Medieval Catholic cathedral on the Ile de la Cite"),
        new("Arc de Triomphe", 48.8738, 2.2950, "Monumental arch honouring those who fought for France"),
        new("Sacre-Coeur",     48.8867, 2.3431, "Roman Catholic minor basilica atop the Butte Montmartre"),
        new("Musee d Orsay",   48.8600, 2.3266, "Museum housed in a former railway station on the Seine"),
    ];

    // Use non-interpolated raw-string literal with __PLACEHOLDER__ tokens
    // replaced at runtime to avoid escaping all JavaScript curly braces.
    private const string HtmlTemplate = """
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8"/>
<meta name="viewport" content="width=device-width,initial-scale=1"/>
<title>Azure Maps - Paris POIs</title>
<style>
*{box-sizing:border-box;margin:0;padding:0}
html,body{height:100%;width:100%;overflow:hidden;font-family:system-ui,sans-serif;background:#1e1e2e}
#map{position:relative;width:100%;height:100%;overflow:hidden;cursor:grab;user-select:none}
#map:active{cursor:grabbing}
.tile{position:absolute;width:256px;height:256px}
#markers{position:absolute;top:0;left:0;pointer-events:none}
.marker{position:absolute;transform:translate(-50%,-100%);pointer-events:auto;cursor:pointer;text-align:center}
.marker-label{background:#111;color:#fff;padding:2px 7px;border-radius:4px;font-size:11px;font-weight:700;white-space:nowrap;box-shadow:0 1px 4px rgba(0,0,0,.5);margin-bottom:3px;display:inline-block}
.marker-dot{width:12px;height:12px;border-radius:50%;background:#d83b01;border:2px solid #fff;box-shadow:0 1px 3px rgba(0,0,0,.5);margin:0 auto}
#popup{position:absolute;background:#fff;border:1px solid #ccc;border-radius:6px;padding:10px 14px;font-size:13px;max-width:220px;box-shadow:0 2px 8px rgba(0,0,0,.2);display:none;z-index:100}
#popup strong{display:block;margin-bottom:4px;font-size:14px;color:#111}
#popup-close{float:right;cursor:pointer;font-size:16px;color:#888;margin-left:8px}
#zoom-ctrl{position:absolute;bottom:16px;right:16px;display:flex;flex-direction:column;gap:4px;z-index:50}
#zoom-ctrl button{width:30px;height:30px;font-size:18px;font-weight:700;background:#fff;border:1px solid #ccc;border-radius:4px;cursor:pointer}
#zoom-ctrl button:hover{background:#eee}
#attrib{position:absolute;bottom:4px;left:4px;font-size:10px;color:#aaa;z-index:50;pointer-events:none}
</style>
</head>
<body>
<div id="map">
  <div id="tiles-layer"></div>
  <div id="markers"></div>
  <div id="popup">
    <span id="popup-close" onclick="closePopup()">&#x2715;</span>
    <strong id="popup-name"></strong>
    <span id="popup-desc"></span>
  </div>
  <div id="zoom-ctrl">
    <button onclick="zoom(1)">+</button>
    <button onclick="zoom(-1)">&minus;</button>
  </div>
  <div id="attrib">&copy; Microsoft Azure Maps</div>
</div>
<script>
(function() {
  var API_KEY = "__API_KEY__";
  var TILE_SIZE = 256;
  var pois = __POIS_JSON__;
  var z = __DEFAULT_ZOOM__;
  var centerLat = __CENTER_LAT__;
  var centerLon = __CENTER_LON__;

  var map = document.getElementById("map");
  var tilesLayer = document.getElementById("tiles-layer");
  var markersEl = document.getElementById("markers");
  var W = map.clientWidth || 600, H = map.clientHeight || 480;

  function lon2x(lon, zoom) { return ((lon + 180) / 360) * Math.pow(2, zoom) * TILE_SIZE; }
  function lat2y(lat, zoom) {
    var r = lat * Math.PI / 180;
    return (1 - (Math.log(Math.tan(r) + 1 / Math.cos(r)) / Math.PI)) / 2 * Math.pow(2, zoom) * TILE_SIZE;
  }
  function x2lon(px, zoom) { return px / (Math.pow(2, zoom) * TILE_SIZE) * 360 - 180; }
  function y2lat(py, zoom) {
    var n = Math.PI - 2 * Math.PI * py / (Math.pow(2, zoom) * TILE_SIZE);
    return 180 / Math.PI * Math.atan(0.5 * (Math.exp(n) - Math.exp(-n)));
  }

  var offsetX = lon2x(centerLon, z) - W / 2;
  var offsetY = lat2y(centerLat, z) - H / 2;
  var rendered = {};

  function tileUrl(tx, ty, tz) {
    return "https://atlas.microsoft.com/map/tile?api-version=2024-04-01&tilesetId=microsoft.base.road&zoom=" + tz + "&x=" + tx + "&y=" + ty + "&tileSize=256&subscription-key=" + API_KEY;
  }

  function renderTiles() {
    var maxTile = Math.pow(2, z);
    var tx0 = Math.floor(offsetX / TILE_SIZE), ty0 = Math.floor(offsetY / TILE_SIZE);
    var tx1 = Math.ceil((offsetX + W) / TILE_SIZE), ty1 = Math.ceil((offsetY + H) / TILE_SIZE);
    var keep = {};
    for (var tx = tx0; tx <= tx1; tx++) {
      for (var ty = ty0; ty <= ty1; ty++) {
        var ntx = ((tx % maxTile) + maxTile) % maxTile;
        var nty = ((ty % maxTile) + maxTile) % maxTile;
        var k = tx + "," + ty;
        keep[k] = 1;
        if (!rendered[k]) {
          var img = document.createElement("img");
          img.className = "tile";
          img.src = tileUrl(ntx, nty, z);
          img.style.left = (tx * TILE_SIZE - offsetX) + "px";
          img.style.top = (ty * TILE_SIZE - offsetY) + "px";
          img.dataset.key = k;
          tilesLayer.appendChild(img);
          rendered[k] = img;
        } else {
          rendered[k].style.left = (tx * TILE_SIZE - offsetX) + "px";
          rendered[k].style.top = (ty * TILE_SIZE - offsetY) + "px";
        }
      }
    }
    for (var k2 in rendered) {
      if (!keep[k2]) { tilesLayer.removeChild(rendered[k2]); delete rendered[k2]; }
    }
  }

  function renderMarkers() {
    markersEl.innerHTML = "";
    pois.forEach(function(p) {
      var px = lon2x(p.lon, z) - offsetX;
      var py = lat2y(p.lat, z) - offsetY;
      var el = document.createElement("div");
      el.className = "marker";
      el.style.left = px + "px";
      el.style.top = py + "px";
      el.innerHTML = '<div class="marker-label">' + p.name + '</div><div class="marker-dot"></div>';
      (function(poi, x, y) {
        el.addEventListener("click", function(e) { e.stopPropagation(); showPopup(x, y, poi.name, poi.description); });
      })(p, px, py);
      markersEl.appendChild(el);
    });
  }

  function render() { renderTiles(); renderMarkers(); }

  function showPopup(px, py, name, desc) {
    var pop = document.getElementById("popup");
    document.getElementById("popup-name").textContent = name;
    document.getElementById("popup-desc").textContent = desc || "";
    pop.style.display = "block";
    var pw = pop.offsetWidth, ph = pop.offsetHeight;
    var x = Math.min(px + 8, W - pw - 8), y = Math.max(py - ph - 12, 8);
    pop.style.left = x + "px"; pop.style.top = y + "px";
  }
  function closePopup() { document.getElementById("popup").style.display = "none"; }
  window.closePopup = closePopup;
  map.addEventListener("click", function() { closePopup(); });

  var drag = null;
  map.addEventListener("mousedown", function(e) { if (e.button !== 0) return; drag = {x: e.clientX, y: e.clientY}; e.preventDefault(); });
  window.addEventListener("mousemove", function(e) {
    if (!drag) return;
    offsetX -= (e.clientX - drag.x); offsetY -= (e.clientY - drag.y);
    drag = {x: e.clientX, y: e.clientY};
    render();
  });
  window.addEventListener("mouseup", function() { drag = null; });

  map.addEventListener("wheel", function(e) {
    e.preventDefault();
    var mx = e.clientX, my = e.clientY;
    var latB = y2lat(offsetY + my, z), lonB = x2lon(offsetX + mx, z);
    z = Math.max(2, Math.min(19, z + (e.deltaY < 0 ? 1 : -1)));
    offsetX = lon2x(lonB, z) - mx;
    offsetY = lat2y(latB, z) - my;
    rendered = {}; tilesLayer.innerHTML = "";
    render();
  }, {passive: false});

  function zoom(dz) {
    var mx = W / 2, my = H / 2;
    var latB = y2lat(offsetY + my, z), lonB = x2lon(offsetX + mx, z);
    z = Math.max(2, Math.min(19, z + dz));
    offsetX = lon2x(lonB, z) - mx;
    offsetY = lat2y(latB, z) - my;
    rendered = {}; tilesLayer.innerHTML = "";
    render();
  }
  window.zoom = zoom;

  // Fit viewport to POIs
  if (pois.length > 0) {
    var lats = pois.map(function(p) { return p.lat; });
    var lons = pois.map(function(p) { return p.lon; });
    centerLat = (Math.min.apply(null, lats) + Math.max.apply(null, lats)) / 2;
    centerLon = (Math.min.apply(null, lons) + Math.max.apply(null, lons)) / 2;
    for (var fz = 14; fz >= 2; fz--) {
      var px1 = lon2x(Math.min.apply(null, lons), fz), px2 = lon2x(Math.max.apply(null, lons), fz);
      var py1 = lat2y(Math.max.apply(null, lats), fz), py2 = lat2y(Math.min.apply(null, lats), fz);
      if ((px2 - px1) < W * 0.85 && (py2 - py1) < H * 0.85) { z = fz; break; }
    }
    offsetX = lon2x(centerLon, z) - W / 2;
    offsetY = lat2y(centerLat, z) - H / 2;
  }
  render();

  // MCP Apps host protocol
  function postToHost(method, params) {
    try { window.parent.postMessage({jsonrpc: "2.0", method: method, params: params || {}}, "*"); } catch(e) {}
  }
  function reportSize() { postToHost("ui/notifications/size-changed", {height: 520}); }
  postToHost("ui/notifications/initialized", {});
  reportSize();
  window.addEventListener("resize", function() {
    W = map.clientWidth; H = map.clientHeight;
    rendered = {}; tilesLayer.innerHTML = "";
    render(); reportSize();
  });
})();
</script>
</body>
</html>
""";

    public AzureMapsHtmlResource(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        _apiKey = configuration["AzureMaps:ApiKey"] is { Length: > 0 } key
            ? key
            : throw new InvalidOperationException(
                "Azure Maps API key is not configured. " +
                "Set the 'AzureMaps__ApiKey' environment variable (or 'AzureMaps:ApiKey' in local settings).");
    }

    public string GenerateHtml()
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var poisJson = JsonSerializer.Serialize(MockPoints.Select(p => new
        {
            name        = p.Name,
            lat         = p.Latitude,
            lon         = p.Longitude,
            description = p.Description,
        }));

        return HtmlTemplate
            .Replace("__API_KEY__", _apiKey)
            .Replace("__POIS_JSON__", poisJson)
            .Replace("__DEFAULT_ZOOM__", DefaultZoom.ToString(inv))
            .Replace("__CENTER_LAT__", DefaultCenterLat.ToString("F6", inv))
            .Replace("__CENTER_LON__", DefaultCenterLon.ToString("F6", inv));
    }
}