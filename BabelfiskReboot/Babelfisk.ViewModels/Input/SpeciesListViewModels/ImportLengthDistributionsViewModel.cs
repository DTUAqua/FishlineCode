using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Babelfisk.BusinessLogic;
using Babelfisk.Entities;
using Babelfisk.Entities.Sprattus;
using Microsoft.Practices.Prism.Commands;
using Microsoft.Win32;

namespace Babelfisk.ViewModels.Input
{
    public partial class ImportLengthDistributionsViewModel : AViewModel
    {
        private DelegateCommand _cmdAddFiles;
        private DelegateCommand<string> _cmdRemoveFile;

        private readonly SpeciesListViewModel _speciesList;
        private readonly Dictionary<string, LengthDistributionCsv> _files =
            new Dictionary<string, LengthDistributionCsv>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, HashSet<string>> _lookups;
        private List<L_LengthMeasureType> _lengthMeasureTypes;


        #region Properties

        public ObservableCollection<string> Files { get; } = new ObservableCollection<string>();
        public ObservableCollection<string> Messages { get; } = new ObservableCollection<string>();
        public ObservableCollection<PreviewRow> Preview { get; } = new ObservableCollection<PreviewRow>();
        public Cruise Cruise
        {
            get { return _speciesList.Cruise; }
        }

        public Trip Trip
        {
            get { return _speciesList.Trip; }
        }

        public Sample Sample
        {
            get { return _speciesList.Sample; }
        }

        public string TripType
        {
            get { return _speciesList?.TripType; }
        }

        #endregion


        public ImportLengthDistributionsViewModel(SpeciesListViewModel speciesList)
        {
            _speciesList = speciesList;
            WindowTitle = "Importér længdefordelinger fra CSV";
            WindowWidth = 1180;
            WindowHeight = 620;
        }

        /// <summary>
        /// Prevents the import window from closing while files are being processed or data is being saved.
        /// </summary>
        public override void FireClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            base.FireClosing(sender, e);

            if (IsLoading)
                e.Cancel = true;
        }

        #region Add Files Command


        public DelegateCommand AddFilesCommand
        {
            get { return _cmdAddFiles ?? (_cmdAddFiles = new DelegateCommand(async () => await AddFilesAsync(null))); }
        }


        /// <summary>
        /// Opens the file picker, loads lookups and validates new files before rebuilding the preview.
        /// </summary>
        public async Task AddFilesAsync(Window owner)
        {
            if (IsLoading)
                return;

            try
            {
                var dialog = new OpenFileDialog
                {
                    Title = "Vælg CSV-filer med længdefordelinger",
                    Filter = "CSV-filer (*.csv)|*.csv",
                    Multiselect = true,
                    CheckFileExists = true
                };
                owner = owner ?? Application.Current.Windows.OfType<Window>().FirstOrDefault(x => x.IsActive);
                if ((owner == null ? dialog.ShowDialog() : dialog.ShowDialog(owner)) != true)
                    return;

                IsLoading = true;
                if (_lookups == null)
                {
                    var lookups = await Task.Run(() => GetImportLookups());
                    _lookups = lookups.Codes;
                    _lengthMeasureTypes = lookups.MeasureTypes;
                }

                foreach (var path in dialog.FileNames)
                {
                    if (_files.ContainsKey(path))
                        continue;

                    var csv = LengthDistributionCsv.Read(path, _speciesList.Cruise.year,
                        _speciesList.Cruise.cruise1, _speciesList.Trip.trip1, _speciesList.Sample.station);
                    csv.ValidateLookups(_lookups);
                    _files.Add(path, csv);
                    Files.Add(path);
                }
                RefreshPreview();
            }
            catch (Exception ex)
            {
                LogError(ex);
                Messages.Add("CSV-filerne kunne ikke behandles. " + ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }


        #endregion


        #region Remove File Command


        public DelegateCommand<string> RemoveFileCommand
        {
            get { return _cmdRemoveFile ?? (_cmdRemoveFile = new DelegateCommand<string>(RemoveFile)); }
        }

        /// <summary>
        /// Removes the selected file and rebuilds the distributions and messages from the remaining files.
        /// </summary>
        private void RemoveFile(string path)
        {
            try
            {
                if(IsLoading || path == null || !_files.Remove(path))
                    return;

                Files.Remove(path);


                RefreshPreview();
            }
            catch(Exception e)
            {
                LogAndDispatchUnexpectedErrorMessage(e);
            }
        }


        #endregion


        /// <summary>
        /// Loads category codes and measurement types through the application's online or cached lookup path.
        /// </summary>
        private static (Dictionary<string, HashSet<string>> Codes, List<L_LengthMeasureType> MeasureTypes) GetImportLookups()
        {
            var manager = new LookupManager();
            var versioning = new LookupDataVersioning();
            var measureTypes = manager.GetLookups(typeof(L_LengthMeasureType), versioning).OfType<L_LengthMeasureType>().ToList();
            var codes = new Dictionary<string, HashSet<string>>
            {
                { "L_Species", GetLookupCodes<L_Species>(manager, versioning, x => x.speciesCode) },
                { "L_LandingCategory", GetLookupCodes<L_LandingCategory>(manager, versioning, x => x.landingCategory) },
                { "L_SizeSortingEU", GetLookupCodes<L_SizeSortingEU>(manager, versioning, x => x.sizeSortingEU.ToString(CultureInfo.InvariantCulture)) },
                { "L_SizeSortingDFU", GetLookupCodes<L_SizeSortingDFU>(manager, versioning, x => x.sizeSortingDFU) },
                { "L_Treatment", GetLookupCodes<L_Treatment>(manager, versioning, x => x.treatment) },
                { "L_SexCode", GetLookupCodes<L_SexCode>(manager, versioning, x => x.sexCode) },
                { "L_LengthMeasureType", new HashSet<string>(measureTypes.Select(x => x.lengthMeasureType), StringComparer.OrdinalIgnoreCase) }
            };
            return (codes, measureTypes);
        }


        /// <summary>
        /// Builds a case-insensitive set of valid codes for one lookup type.
        /// </summary>
        private static HashSet<string> GetLookupCodes<T>(LookupManager manager, LookupDataVersioning versioning,
                                                         Func<T, string> getCode)
        {
            var lookups = manager.GetLookups(typeof(T), versioning).OfType<T>();
            return new HashSet<string>(lookups.Select(getCode), StringComparer.OrdinalIgnoreCase);
        }


        /// <summary>
        /// Groups measurements into distributions, resolves matching arts-list rows and builds validation messages.
        /// </summary>
        private void RefreshPreview()
        {
            var hasWeightColumn = _files.Values.Any(x => x.HasWeightColumn);
            var previousRows = Preview.ToLookup(x => (x.Species, x.Category));
            Preview.Clear();
            Messages.Clear();

            foreach (var file in _files)
            {
                foreach (var error in file.Value.Errors)
                    Messages.Add($"{Path.GetFileName(file.Key)} — {error}");
            }

            if (Messages.Count > 0)
                Messages.Insert(0, "CSV-rækker med læsefejl eller stationsafvigelser vises ikke i tabellen.");

            var filesByMeasurement = _files.SelectMany(file => file.Value.Measurements
                                           .Select(measurement => new { Measurement = measurement, File = file.Key }))
                                           .ToDictionary(x => x.Measurement, x => x.File);

            var groups = filesByMeasurement.Keys.GroupBy(x => new
            {
                x.Species, x.LandingCategory, x.Sex, x.Roe, x.SizeSortingEU,
                x.HasSizeSortingEUColumn, x.SizeSortingDFU, x.Treatment
            });

            foreach (var group in groups.OrderBy(x => x.Key.Species))
            {
                var key = group.Key;
                var targets = _speciesList.Items.Where(item =>
                {
                    var row = item.SpeciesListEntity;
                    return row.ChangeTracker.State != ObjectState.Deleted &&
                        LengthDistributionCsv.Same(row.speciesCode, key.Species) &&
                        LengthDistributionCsv.MatchesCategory(key.LandingCategory, row.landingCategory) &&
                        LengthDistributionCsv.MatchesCategory(key.Sex, row.sexCode) &&
                        LengthDistributionCsv.MatchesCategory(key.Roe, row.ovigorous) &&
                        LengthDistributionCsv.MatchesCategory(key.SizeSortingDFU, row.sizeSortingDFU) &&
                        LengthDistributionCsv.MatchesCategory(GetImportTreatment(key.Treatment), row.treatment) &&
                        row.sizeSortingEU == key.SizeSortingEU;
                }).Select(x => new PreviewTarget(x)).ToArray();

                var lengths = group.GroupBy(x => x.Length)
                                   .OrderBy(x => x.Key)
                                   .Select(x => new LengthPreview(x.Key, x.Count(), x.Any(y => y.WeightG.HasValue) ? x.Sum(y => y.WeightG) : null))
                                   .ToArray();

                var species = _speciesList.Species.FirstOrDefault(x => LengthDistributionCsv.Same(x.speciesCode, key.Species));

                var defaultType = _lengthMeasureTypes.FirstOrDefault(x => x.L_lengthMeasureTypeId == species?.standardLengthMeasureTypeId);

                var types = group.Select(x => x.MeasureType.Length == 0 ? defaultType?.lengthMeasureType : x.MeasureType).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

                var measureType = types.Length == 1 ? _lengthMeasureTypes.FirstOrDefault(x => LengthDistributionCsv.Same(x.lengthMeasureType, types[0])) : null;
               
                var categories = new[] { key.LandingCategory, key.HasSizeSortingEUColumn ? key.SizeSortingEU?.ToString() ?? "" : null, key.SizeSortingDFU, key.Treatment, key.Sex, key.Roe };
                var category = string.Join(" / ", categories.Select(x => x ?? "Ikke i CSV"));
                var warnings = new List<string>();

                if (targets.Length == 0 && string.IsNullOrEmpty(key.LandingCategory) && !_speciesList.TripType.IsVID())
                    warnings.Add("Landingskategori er ikke udfyldt i CSV-filen.");

                var ages = group.Where(x => x.Age.HasValue)
                                .GroupBy(x => new { x.Length, Age = x.Age.Value })
                                .OrderBy(x => x.Key.Length)
                                .ThenBy(x => x.Key.Age)
                                .Select(x => new AgePreview(x.Key.Length, x.Key.Age, x.Count())).ToArray();

                var previewRow = new PreviewRow(key.Species, category, categories, string.Join(", ", types.Select(x => x ?? "Mangler")), lengths, ages, targets);
                previewRow.LengthMeasureTypeId = measureType?.L_lengthMeasureTypeId;
                previewRow.HasWeightColumn = hasWeightColumn;
                previewRow.RowNumber = Preview.Count + 1;

                var errors = group.Where(x => x.LookupError != null)
                                  .GroupBy(x => new { File = filesByMeasurement[x], x.LookupError })
                                  .Select(x => string.Format("{0}, linje {1}: {2}", Path.GetFileName(x.Key.File), string.Join(", ", x.Select(y => y.LineNumber)), x.Key.LookupError))
                                  .ToList();

                if (types.Contains(null))
                    errors.Add("Måletype mangler, og arten har ingen standardmåletype.");

                else if (types.Length > 1)
                    errors.Add("Fordelingen indeholder flere måletyper. LAV bruger én type pr. fordeling.");

                if (errors.Count == 0 && targets.Length == 0 && !TryCreateSpeciesList(previewRow, out _, out var validationError))
                    errors.Add(validationError);

                previewRow.HasImportErrors = errors.Count > 0;
                previewRow.IsSelectedForImport = !previewRow.HasImportErrors;
                warnings.InsertRange(0, errors);

                foreach (var warning in warnings)
                {
                    var message = string.Format("Række #{0}: {1}", previewRow.RowNumber, warning);
                    if (previewRow.WarningMessage == null)
                        previewRow.WarningMessage = message;
                    Messages.Add(message);
                }

                var previous = previousRows[(key.Species, category)].FirstOrDefault();

                if (previous != null && !previous.HasImportErrors)
                    previewRow.IsSelectedForImport = previous.IsSelectedForImport;

                previewRow.IsExpanded = previous != null && previous.IsExpanded;

                if (targets.Length > 1)
                {
                    var previousTarget = previous?.SelectedTarget;
                    previewRow.SelectedTarget = targets.FirstOrDefault(x => x.Item == previousTarget?.Item);
                }

                Preview.Add(previewRow);
            }
        }


        /// <summary>
        /// Represents an existing arts-list row that an imported distribution can target, including its current LAV count.
        /// </summary>
        public sealed class PreviewTarget
        {
            #region Properties

            public string Label { get; }
            internal SpeciesListItem Item { get; }
            internal bool HasSubSample { get; }
            public bool HasDistribution { get; }
            public long FishCount { get; }

            #endregion

            internal PreviewTarget(SpeciesListItem item)
            {
                Item = item;
                var row = item.SpeciesListEntity;
                Label = $"#{item.Index} | {row.landingCategory ?? "—"} | {row.sizeSortingEU?.ToString() ?? "—"} | " +
                        $"{row.sizeSortingDFU ?? "—"} | {row.treatment ?? "—"} | {row.sexCode ?? "—"} | Rogn {row.ovigorous ?? "—"}";
                
                if (item is SpeciesListREKItem rek && !string.IsNullOrEmpty(rek.ApplicationCode))
                    Label += " | " + rek.ApplicationCode;

                var sample = FindRepresentativeSubSample(row);

                var animals = sample?.Animal.Where(x => !x.HasIndividNum).ToArray();
              
                HasSubSample = sample != null;

                HasDistribution = animals != null && animals.Length > 0;

                FishCount = animals?.Sum(x => (long)x.number) ?? 0;
            }
        }


        /// <summary>
        /// Represents one grouped CSV distribution with its target, validation feedback and import selection.
        /// Also provides the length and age details shown when the row is expanded.
        /// </summary>
        public sealed class PreviewRow : AViewModel
        {
            private PreviewTarget _selectedTarget;
            private bool _blnIsExpanded;
            private bool _blnIsSelectedForImport;
            private DelegateCommand _cmdToggleDistribution;
            private DelegateCommand _cmdToggleImportSelection;


            #region Properties


            public int RowNumber { get; internal set; }
            public bool HasWeightColumn { get; internal set; }
            public string WarningMessage { get; internal set; }
            public bool HasImportErrors { get; internal set; }
            internal int? LengthMeasureTypeId { get; set; }
            internal bool WasImported { get; private set; }

            public bool IsSelectedForImport
            {
                get { return _blnIsSelectedForImport; }
                set
                {
                    var selected = value && !HasImportErrors && !WasImported;
                    if(_blnIsSelectedForImport == selected)
                        return;

                    _blnIsSelectedForImport = selected;
                    RaisePropertyChanged(() => IsSelectedForImport);
                }
            }

            public string Species { get; }
            public string Category { get; }
            public string LandingCategory { get; }
            public string SizeSortingEU { get; }
            public string SizeSortingDFU { get; }
            public string Treatment { get; }
            public string Sex { get; }
            public string Roe { get; }
            public string MeasureTypes { get; }
            public LengthPreview[] LengthDistribution { get; }
            public AgePreview[] Ages { get; }

            public bool IsExpanded
            {
                get { return _blnIsExpanded; }
                set
                {
                    if(_blnIsExpanded == value)
                        return;

                    _blnIsExpanded = value;
                    RaisePropertyChanged(() => IsExpanded);
                }
            }
            public int LengthCount
            {
                get { return LengthDistribution.Length; }
            }

            public int FishCount
            {
                get { return LengthDistribution.Sum(x => x.Count); }
            }

            public PreviewTarget[] Targets { get; }

            public long? ExistingFishCount
            {
                get { return SelectedTarget?.FishCount; }
            }

            public bool RequiresTargetSelection
            {
                get { return Targets.Length > 1 && SelectedTarget == null; }
            }

            public bool ReplacesDistribution
            {
                get { return SelectedTarget != null && SelectedTarget.HasDistribution; }
            }

            public string Action
            {
                get
                {
                    if(HasImportErrors)
                        return "Importeres ikke";
                    if(WasImported)
                        return "Importeret";
                    if(Targets.Length == 0)
                        return "Opret række (vægt x)";
                    if(SelectedTarget == null)
                        return "Vælg artslisterække";
                    if(!SelectedTarget.HasSubSample)
                        return "Opret delprøve";

                    return ReplacesDistribution ? "Overskriv fordeling" : "Tilføj fordeling";
                }
            }

            public PreviewTarget SelectedTarget
            {
                get { return _selectedTarget; }
                set
                {
                    if(_selectedTarget == value)
                        return;

                    _selectedTarget = value;
                    RaisePropertyChanged(() => SelectedTarget);
                    RaisePropertyChanged(() => ExistingFishCount);
                    RaisePropertyChanged(() => RequiresTargetSelection);
                    RaisePropertyChanged(() => ReplacesDistribution);
                    RaisePropertyChanged(() => Action);
                }
            }

            #endregion


            /// <summary>
            /// Marks a successfully saved distribution and clears its import selection.
            /// </summary>
            internal void MarkImported()
            {
                WasImported = true;
                IsSelectedForImport = false;
                ToggleImportSelectionCommand.RaiseCanExecuteChanged();
                RaisePropertyChanged(() => Action);
            }
          

            public DelegateCommand ToggleImportSelectionCommand
            {
                get
                {
                    return _cmdToggleImportSelection ?? (_cmdToggleImportSelection = new DelegateCommand(
                        () => IsSelectedForImport = !IsSelectedForImport, () => !HasImportErrors && !WasImported));
                }
            }


            public DelegateCommand ToggleDistributionCommand
            {
                get
                {
                    return _cmdToggleDistribution ??
                        (_cmdToggleDistribution = new DelegateCommand(() => IsExpanded = !IsExpanded));
                }
            }


            internal PreviewRow(string species, string category, string[] categories, string measureTypes,
                                LengthPreview[] lengths, AgePreview[] ages, PreviewTarget[] targets)
            {
                Species = species;
                Category = category;
                LandingCategory = categories[0];
                SizeSortingEU = categories[1];
                SizeSortingDFU = categories[2];
                Treatment = categories[3];
                Sex = categories[4];
                Roe = categories[5];
                MeasureTypes = measureTypes;
                LengthDistribution = lengths;
                Ages = ages;
                Targets = targets;
                _selectedTarget = targets.Length == 1 ? targets[0] : null;
            }

          
        }

        /// <summary>
        /// Holds the fish count and optional total recorded weight for one length in millimetres.
        /// Used by the expanded length table and the length-and-count import.
        /// </summary>
        public sealed class LengthPreview
        {
            #region Properties

            public int Length { get; }
            public int Count { get; }
            public decimal? TotalWeight { get; }

            #endregion

            internal LengthPreview(int length, int count, decimal? totalWeight)
            {
                Length = length;
                Count = count;
                TotalWeight = totalWeight;
            }
        }

        /// <summary>
        /// Holds the fish count for one length and age combination in the expanded age preview.
        /// </summary>
        public sealed class AgePreview
        {
            #region Properties

            public int Length { get; }
            public int Age { get; }
            public int Count { get; }

            #endregion


            internal AgePreview(int length, int age, int count)
            {
                Length = length;
                Age = age;
                Count = count;
            }

          
        }
    }
}
