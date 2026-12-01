using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Anchor.Core;
using Babelfisk.BusinessLogic;
using Babelfisk.BusinessLogic.DataInput;
using Babelfisk.Entities;
using Babelfisk.Entities.Sprattus;
using Microsoft.Practices.Prism.Commands;

namespace Babelfisk.ViewModels.Input
{
    public partial class ImportLengthDistributionsViewModel
    {
        private DelegateCommand _cmdImport;
        private int _importProgress;
        private int _importTotal;
        private bool _isImporting;
        private readonly Dictionary<(string Species, string Category), int> _savedSpeciesListIds =
            new Dictionary<(string Species, string Category), int>();

        #region Properties

        internal bool HasSavedChanges { get; private set; }

        public int ImportProgress
        {
            get { return _importProgress; }
            private set
            {
                _importProgress = value;
                RaisePropertyChanged(() => ImportProgress);
                RaisePropertyChanged(() => ProgressText);
            }
        }

        public int ImportTotal
        {
            get { return _importTotal; }
            private set
            {
                _importTotal = value;
                RaisePropertyChanged(() => ImportTotal);
                RaisePropertyChanged(() => ProgressText);
            }
        }

        public bool IsProgressIndeterminate
        {
            get { return !_isImporting; }
        }

        public string ProgressText
        {
            get { return _isImporting ? string.Format("Behandlet {0} af {1} rækker", ImportProgress, ImportTotal) : "Indlæser CSV-filer og kodelister…"; }
        }

        public DelegateCommand ImportCommand
        {
            get { return _cmdImport ?? (_cmdImport = new DelegateCommand(async () => await ImportAsync())); }
        }

        #endregion

        /// <summary>
        /// Builds a new arts-list row with representative step-0 weight x and runs the manual-entry validation.
        /// </summary>
        private bool TryCreateSpeciesList(PreviewRow row, out SpeciesList speciesList, out string error)
        {
            speciesList = null;
            var item = _speciesList.GetNewSpeciesListItem();
            if (item == null)
            {
                error = "Turtypen understøtter ikke oprettelse af artslisterækker.";
                return false;
            }

            item.Species = row.Species;
            item.LandingCategory = NullIfEmpty(row.LandingCategory);
            item.SizeSorting = (row.SizeSortingEU ?? "").TryParseInt32(out var sorting) ? (int?)sorting : null;
            item.SizeSortingDFU = NullIfEmpty(row.SizeSortingDFU);
            item.Treatment = GetImportTreatment(row.Treatment);
            item.Sex = NullIfEmpty(row.Sex);
            item.SpeciesListEntity.ovigorous = NullIfEmpty(row.Roe)?.ToLowerInvariant();
            item.SubSampleWeightStep0 = "x";
            item.BeforeSave();
            item.ValidateAllProperties();
            error = item.HasErrors ? item.Error ?? "Artslisterækken kunne ikke valideres." : null;
            speciesList = item.SpeciesListEntity;
            return !item.HasErrors;
        }

        private static string NullIfEmpty(string value)
        {
            return string.IsNullOrEmpty(value) ? null : value;
        }


        /// <summary>
        /// Resolves the treatment used for both matching and creating an imported arts-list row.
        /// </summary>
        private static string GetImportTreatment(string treatment)
        {
            return string.IsNullOrEmpty(treatment) ? "UR" : treatment;
        }


        /// <summary>
        /// Handles unexpected exceptions from import preparation and the asynchronous save workflow.
        /// </summary>
        /// <returns></returns>
        private async Task ImportAsync()
        {
            try
            {
                await ImportSelectedRowsAsync();
            }
            catch (Exception e)
            {
                LogAndDispatchUnexpectedErrorMessage(e);
            }
        }

        // Validates selected targets, confirms replacements and saves each distribution with per-row feedback.
        private async Task ImportSelectedRowsAsync()
        {
            if (IsLoading)
                return;

            var rows = Preview.Where(x => x.IsSelectedForImport && !x.HasImportErrors && !x.WasImported).ToList();
            if (rows.Count == 0)
            {
                AppRegionManager.ShowMessageBox("Vælg mindst én fordeling til import.");
                return;
            }

            var plans = new List<(PreviewRow Row, int? SpeciesListId, SpeciesList NewSpeciesList)>();
            foreach (var row in rows)
            {
                int? speciesListId = row.SelectedTarget?.Item.SpeciesListEntity.speciesListId;
                if (_savedSpeciesListIds.TryGetValue((row.Species, row.Category), out var savedId))
                    speciesListId = savedId;

                if (!speciesListId.HasValue && row.Targets.Length > 0)
                {
                    AppRegionManager.ShowMessageBox($"Vælg en artslisterække for række #{row.RowNumber}.");
                    return;
                }
                if (!row.LengthMeasureTypeId.HasValue)
                {
                    AppRegionManager.ShowMessageBox($"Række #{row.RowNumber} mangler en gyldig måletype.");
                    return;
                }

                SpeciesList newSpeciesList = null;
                if (!speciesListId.HasValue && !TryCreateSpeciesList(row, out newSpeciesList, out var error))
                {
                    AppRegionManager.ShowMessageBox($"Række #{row.RowNumber}: {error}");
                    return;
                }
                plans.Add((row, speciesListId, newSpeciesList));
            }

            var groups = plans.GroupBy(x =>
            {
                if (x.SpeciesListId.HasValue)
                    return (object)x.SpeciesListId.Value;

                var row = x.NewSpeciesList;
                return (object)(row.speciesCode, NullIfEmpty(row.landingCategory), row.sizeSortingEU,
                    NullIfEmpty(row.sizeSortingDFU), row.treatment, NullIfEmpty(row.sexCode),
                    NullIfEmpty(row.ovigorous), row.applicationId);
            }).Select(x => x.ToList()).ToList();

            foreach (var group in groups)
            {
                if (group.Select(x => x.Row.LengthMeasureTypeId).Distinct().Count() > 1)
                {
                    AppRegionManager.ShowMessageBox("Fordelinger til samme artslisterække har forskellige måletyper: " +
                        string.Join(", ", group.Select(x => "#" + x.Row.RowNumber)) + ".");
                    return;
                }

                // Validate the combined count before any parent records are saved.
                MergeLengthDistributions(group.Select(x => x.Row));
            }

            if (plans.Any(x => x.Row.ReplacesDistribution || x.SpeciesListId.HasValue && x.Row.SelectedTarget == null) &&
                AppRegionManager.ShowMessageBox("Eksisterende længdefordelinger overskrives. Tilknyttet vægt og alder på erstattede længder slettes. Vil du fortsætte?",
                    MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                return;

            ImportProgress = 0;
            ImportTotal = rows.Count;
            _isImporting = true;
            RaisePropertyChanged(() => IsProgressIndeterminate);
            RaisePropertyChanged(() => ProgressText);
            IsLoading = true;
            try
            {
                var sampleId = _speciesList.Sample.sampleId;
                var updateCount = !_speciesList.TripType.IsHVN();
                foreach (var group in groups)
                {
                    var plan = group[0];
                    bool savedParent = false;
                    try
                    {
                        var parent = await Task.Run(() => SaveImportParent(sampleId, plan.SpeciesListId, plan.NewSpeciesList));
                        savedParent = parent.Saved;
                        HasSavedChanges |= savedParent;
                        foreach (var entry in group)
                            _savedSpeciesListIds[(entry.Row.Species, entry.Row.Category)] = parent.SpeciesList.speciesListId;

                        await Task.Run(() => SaveDistribution(parent.SpeciesList, group.Select(x => x.Row).ToList(), updateCount,
                            group.Any(x => x.Row.ReplacesDistribution || x.SpeciesListId.HasValue && x.Row.SelectedTarget == null)));
                        HasSavedChanges = true;
                        foreach (var entry in group)
                        {
                            entry.Row.MarkImported();
                            Messages.Add($"Række #{entry.Row.RowNumber}: Længdefordelingen er importeret.");
                        }
                    }
                    catch (Exception ex)
                    {
                        LogError(ex);
                        var prefix = savedParent ? "Artslisterækken og delprøven er gemt. " : "";
                        foreach (var entry in group)
                            Messages.Add($"Række #{entry.Row.RowNumber}: {prefix}Længdefordelingen blev ikke gemt. {ex.Message}");
                    }
                    finally
                    {
                        ImportProgress += group.Count;
                    }
                }
            }
            finally
            {
                IsLoading = false;
                _isImporting = false;
                RaisePropertyChanged(() => IsProgressIndeterminate);
                RaisePropertyChanged(() => ProgressText);
            }
        }

        // Saves a missing arts-list row or representative subsample before animals are inserted.
        private static (SpeciesList SpeciesList, bool Saved) SaveImportParent(int sampleId, int? speciesListId, SpeciesList newSpeciesList)
        {
            var manager = new DataInputManager();
            var row = speciesListId.HasValue ? ReadSpeciesList(manager, speciesListId.Value) : newSpeciesList;
            if (row == null || row.sampleId != sampleId)
                throw new InvalidOperationException("Artslisterækken findes ikke længere på stationen.");

            var subSample = FindRepresentativeSubSample(row);
            if (speciesListId.HasValue && subSample != null)
                return (row, false);

            if (subSample == null)
            {
                subSample = row.SubSample.FirstOrDefault(x => x.IsRepresentative && x.stepNum == 0);
                if (subSample == null)
                {
                    subSample = new SubSample { representative = "ja", stepNum = 0 };
                    row.SubSample.Add(subSample);
                }
                subSample.subSampleWeight = null;
                subSample.sumAnimalWeights = true;
            }
            if (row.ChangeTracker.State == ObjectState.Unchanged)
                row.MarkAsModified();

            var saveItems = new List<SpeciesList> { row };
            CheckSaveResult(manager.SaveSpeciesListItems(ref saveItems));
            return (saveItems.Single(), true);
        }

        // Loads the arts-list row and animal details required to replace its length distribution.
        private static SpeciesList ReadSpeciesList(DataInputManager manager, int speciesListId)
        {
            return manager.GetEntity<SpeciesList>(speciesListId, "SubSample.Animal.Age",
                "SubSample.Animal.AnimalFiles", "SubSample.Animal.AnimalInfo.R_AnimalInfoReference");
        }

        // Selects the highest representative step with a weight, landing weight or x.
        private static SubSample FindRepresentativeSubSample(SpeciesList row)
        {
            return row.SubSample.Where(x => x.IsRepresentative &&
                (x.subSampleWeight.HasValue || x.landingWeight.HasValue || x.sumAnimalWeights == true))
                .OrderByDescending(x => x.stepNum).FirstOrDefault();
        }

        // Replaces representative LAV records through the manual save path, preserving single-fish records.
        private static void SaveDistribution(SpeciesList parent, List<PreviewRow> rows, bool updateCount, bool allowOverwrite)
        {
            var lengths = MergeLengthDistributions(rows);
            var manager = new DataInputManager();
            var speciesList = ReadSpeciesList(manager, parent.speciesListId);
            var sample = speciesList == null ? null : FindRepresentativeSubSample(speciesList);
            if (sample == null || sample.subSampleId == 0)
                throw new InvalidOperationException("Den repræsentative delprøve kunne ikke findes efter gemning.");

            var existing = sample.Animal.Where(x => !x.HasIndividNum).ToList();
            if (existing.Count > 0 && !allowOverwrite)
                throw new InvalidOperationException("Artslisterækken har nu en længdefordeling. Åbn importen igen for at kontrollere overskrivningen.");

            var speciesListUpdate = CreateSpeciesListCountUpdate(speciesList, updateCount, lengths.Sum(x => x.Count));

            var changes = new List<LavSFTransferItem>();
            foreach (var animal in existing)
            {
                var item = new LavSFTransferItem
                {
                    Animal = animal,
                    SubSampleId = sample.subSampleId,
                    Ages = animal.Age.ToList(),
                    AnimalFiles = animal.AnimalFiles.ToList(),
                    AnimalInfo = animal.AnimalInfo.SingleOrDefault()
                };
                if (item.AnimalInfo != null)
                {
                    item.AnimalInfoReferences = item.AnimalInfo.R_AnimalInfoReference.ToList();
                    foreach (var reference in item.AnimalInfoReferences)
                        reference.MarkAsDeleted();
                    item.AnimalInfo.MarkAsDeleted();
                }
                foreach (var age in item.Ages)
                    age.MarkAsDeleted();
                foreach (var file in item.AnimalFiles)
                    file.MarkAsDeleted();
                animal.MarkAsDeleted();
                changes.Add(item);
            }

            changes.AddRange(lengths.Select(x => new LavSFTransferItem
            {
                SubSampleId = sample.subSampleId,
                Animal = new Animal
                {
                    subSampleId = sample.subSampleId,
                    length = x.Length,
                    number = x.Count,
                    lengthMeasureUnit = "MM",
                    lengthMeasureTypeId = rows[0].LengthMeasureTypeId,
                    sexCode = speciesList.sexCode
                }
            }));
            CheckSaveResult(manager.SaveLavSFItems(speciesListUpdate, changes));
        }

        /// <summary>
        /// Sums counts per length across selected distributions sharing the same arts-list target.
        /// </summary>
        private static LengthPreview[] MergeLengthDistributions(IEnumerable<PreviewRow> rows)
        {
            var lengths = rows.SelectMany(x => x.LengthDistribution).GroupBy(x => x.Length).OrderBy(x => x.Key)
                .Select(x => new LengthPreview(x.Key, x.Sum(y => y.Count), null)).ToArray();
            lengths.Sum(x => x.Count);
            return lengths;
        }

        // Creates a scalar-only arts-list payload and updates its count without tracking subsample relationship changes.
        private static SpeciesList CreateSpeciesListCountUpdate(SpeciesList speciesList, bool updateCount, int fishCount)
        {
            // Send scalar values only. Removing a navigation collection from a tracked clone records relationship changes.
            var update = new SpeciesList();
            speciesList.CopyEntityValueTypesTo(update);
            update.AcceptChanges();
            if (updateCount && update.number != fishCount)
                update.number = fishCount;

            return update;
        }

        // Turns an unsuccessful save response into an exception handled by the import workflow.
        private static void CheckSaveResult(DatabaseOperationResult result)
        {
            if (result.DatabaseOperationStatus != DatabaseOperationStatus.Successful)
                throw new InvalidOperationException(result.UIMessage ?? result.Message);
        }
    }
}
