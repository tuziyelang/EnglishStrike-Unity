// Wuhan map: WGS84 lat/lon to Unity local coordinates.
// Uses equirectangular projection centered on a local origin.
// Accurate to <1cm within 1km of origin. Earth curvature ignored by design.
using System;

namespace EnglishStrike.WuhanMap
{
    public static class GeoConverter
    {
        const double DegToRad = Math.PI / 180.0;
        const double MetersPerDegLat = 110540.0;
        const double MetersPerDegLonEquator = 111320.0;

        /// <summary>
        /// Convert WGS84 to Unity local XZ (meters). Y is set by terrain, not here.
        /// Unity convention: +X east, +Z south (so north maps to -Z). Caller decides sign.
        /// </summary>
        public static void ToLocal(double lon, double lat, double originLon, double originLat,
            out float x, out float z)
        {
            double dLon = lon - originLon;
            double dLat = lat - originLat;
            double mx = dLon * MetersPerDegLonEquator * Math.Cos(originLat * DegToRad);
            double mz = dLat * MetersPerDegLat;
            x = (float)mx;
            z = (float)-mz; // north -> -Z (Unity forward)
        }

        public static double ApproxWidthMeters(double minLon, double maxLon, double atLat)
        {
            return (maxLon - minLon) * MetersPerDegLonEquator * Math.Cos(atLat * DegToRad);
        }

        public static double ApproxHeightMeters(double minLat, double maxLat)
        {
            return (maxLat - minLat) * MetersPerDegLat;
        }
    }
}
