using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Anchor.Core;
using Microsoft.VisualBasic.FileIO;

namespace Babelfisk.ViewModels.Input
{
    internal sealed class LengthDistributionCsv
    {
        internal sealed class Measurement
        {
            public string Species, LandingCategory, Sex, Roe, MeasureType, SizeSortingDFU, Treatment;
            public int? SizeSortingEU;
            public bool HasSizeSortingEUColumn;
            public int Length;
            public long LineNumber;
            public string LookupError;
            public decimal? WeightG;
            public int? Age;
        }

        public List<Measurement> Measurements { get; } = new List<Measurement>();
        public bool HasWeightColumn { get; private set; }
        public List<string> Errors { get; } = new List<string>();

        /// <summary>
        /// Reads CSV measurements by column name and records malformed rows or station mismatches.
        /// </summary>
        public static LengthDistributionCsv Read(string path, int year, string cruise, string trip, string station)
        {
            var result = new LengthDistributionCsv();
            try
            {
                using (var parser = new TextFieldParser(path))
                {
                    parser.SetDelimiters(",");
                    var firstLine = parser.PeekChars(4096);
                    if (firstLine != null && firstLine.Split(';').Any(x => Same(x.Trim().Trim('"'), "Year")))
                        parser.SetDelimiters(";");

                    var headers = parser.ReadFields() ?? new string[0];
                    var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < headers.Length; i++)
                    {
                        var header = headers[i].Trim();
                        if (columns.ContainsKey(header))
                            throw new FormatException("Kolonnen findes flere gange: " + header);
                       
                        columns.Add(header, i);
                    }

                    result.HasWeightColumn = columns.ContainsKey("WeightG");
                    var required = new[] { "Year", "Cruise", "Trip", "Station", "Length", "Unit", "L_Species" };
                    var missing = required.Where(x => !columns.ContainsKey(x)).ToArray();

                    if (missing.Length > 0)
                        throw new FormatException("Manglende kolonner: " + string.Join(", ", missing));

                    while (!parser.EndOfData)
                    {
                        var line = parser.LineNumber;
                        try
                        {
                            var fields = parser.ReadFields();
                            if (fields == null || fields.Length != headers.Length)
                                throw new FormatException("Rækken har et andet antal felter end overskriften.");

                            Func<string, string> value = name => columns.TryGetValue(name, out var index) ? fields[index].Trim() : "";
                            Func<string, string> category = name => columns.ContainsKey(name) ? value(name).ToUpperInvariant() : null;

                            if (!value("Year").TryParseInt32(out var rowYear) || rowYear != year || !Same(value("Cruise"), cruise) || !Same(value("Trip"), trip) || !Same(value("Station"), station))
                                throw new FormatException($"Rækken tilhører {value("Year")} / {value("Cruise")} / {value("Trip")} / {value("Station")}.");

                            var species = value("L_Species");

                            if (species.Length == 0)
                                throw new FormatException("Artskode mangler.");

                            var sorting = value("L_SizeSortingEU");
                            int? sizeSorting = null;

                            if (sorting.Length > 0)
                            {
                                if (!sorting.TryParseInt32(out var code) || code < 0)
                                    throw new FormatException("Ugyldig EU-størrelsessortering: " + sorting);
                                sizeSorting = code;
                            }

                            var roe = value("L_Ovigorous").ToUpperInvariant();

                            if (roe != "" && roe != "JA" && roe != "NEJ")
                                throw new FormatException("Ugyldig rognkode: " + roe);

                            result.Measurements.Add(new Measurement
                            {
                                Species = species.ToUpperInvariant(),
                                LandingCategory = category("L_LandingCategory"),
                                Sex = category("L_SexCode"),
                                Roe = category("L_Ovigorous"),
                                SizeSortingEU = sizeSorting,
                                HasSizeSortingEUColumn = columns.ContainsKey("L_SizeSortingEU"),
                                SizeSortingDFU = category("L_SizeSortingDFU"),
                                Treatment = category("L_Treatment"),
                                MeasureType = value("L_LengthMeasureType").ToUpperInvariant(),
                                Length = ToMillimetres(value("Length"), value("Unit")),
                                LineNumber = line,
                                WeightG = ReadWeight(value("WeightG")),
                                Age = ReadAge(value("Age"))
                            });
                        }
                        catch (MalformedLineException ex)
                        {
                            result.Errors.Add($"Linje {ex.LineNumber}: Ugyldig CSV-række.");
                        }
                        catch (FormatException ex)
                        {
                            result.Errors.Add($"Linje {line}: {ex.Message}");
                        }
                    }
                    if (result.Measurements.Count == 0 && result.Errors.Count == 0)
                        result.Errors.Add("Filen indeholder ingen målinger.");
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                       ex is FormatException || ex is MalformedLineException)
            {
                result.Errors.Add(ex.Message);
            }
            return result;
        }


        /// <summary>
        /// Marks measurements containing unknown lookup codes so their distributions can be excluded from import.
        /// </summary>
        public void ValidateLookups(Dictionary<string, HashSet<string>> lookups)
        {
            foreach (var measurement in Measurements)
            {
                var codes = new Dictionary<string, string>
                {
                    { "L_Species", measurement.Species },
                    { "L_LandingCategory", measurement.LandingCategory },
                    { "L_SizeSortingEU", measurement.SizeSortingEU?.ToString(CultureInfo.InvariantCulture) },
                    { "L_SizeSortingDFU", measurement.SizeSortingDFU },
                    { "L_Treatment", measurement.Treatment },
                    { "L_SexCode", measurement.Sex },
                    { "L_LengthMeasureType", measurement.MeasureType }
                };
                var invalidCodes = codes.Where(x => !string.IsNullOrEmpty(x.Value) && !lookups[x.Key].Contains(x.Value)).Select(x => string.Format("{0} = '{1}'", x.Key, x.Value)).ToArray();
               
                measurement.LookupError = invalidCodes.Length == 0 ? null : string.Format("Ukendte opslag: {0}.", string.Join(", ", invalidCodes));
            }
        }


        internal static bool Same(string left, string right)
        {
            return string.Equals(left ?? "", right ?? "", StringComparison.OrdinalIgnoreCase);
        }


        /// <summary>
        /// Matches category values exactly, treating a missing CSV column and an empty value as equivalent.
        /// </summary>
        internal static bool MatchesCategory(string csvValue, string rowValue)
        {
            return Same(csvValue, rowValue);
        }


        /// <summary>
        /// Converts MM, CM or semicentimetres to whole millimetres and rejects lengths outside the supported range.
        /// </summary>
        private static int ToMillimetres(string value, string unit)
        {
            int factor;
            switch (unit.ToUpperInvariant())
            {
                case "MM": factor = 1; break;
                case "CM": factor = 10; break;
                case "SC": factor = 5; break;
                default: throw new FormatException("Ukendt længdeenhed: " + unit);
            }

            if (!value.TryParseDecimal(out var length) ||
                length <= 0 || length > (decimal)int.MaxValue / factor || length * factor < 1)
            {
                throw new FormatException("Ugyldig længde: " + value);
            }

            return (int)(length * factor);
        }


        /// <summary>
        /// Reads an optional weight in grams for the preview.
        /// </summary>
        private static decimal? ReadWeight(string value)
        {
            if (value.Length == 0)
                return null;

            if (value.TryParseDecimal(out var weight))
                return weight;

            throw new FormatException("Ugyldig vægt i gram: " + value);
        }


        /// <summary>
        /// Reads an optional non-negative age for the preview.
        /// </summary>
        private static int? ReadAge(string value)
        {
            if (value.Length == 0)
                return null;

            if (value.TryParseInt32(out var age) && age >= 0)
                return age;

            throw new FormatException("Ugyldig alder: " + value);
        }
    }
}
