namespace AzureMapsMcpFunction.Models;

/// <summary>Represents a geographic point of interest on the map.</summary>
public record MapPoint(
    string Name,
    double Latitude,
    double Longitude,
    string Description);
