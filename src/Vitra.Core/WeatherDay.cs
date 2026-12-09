using System;

namespace Vitra.Core;

public sealed record WeatherDay(DateTime Date, double MinC, double MaxC, int Code);
