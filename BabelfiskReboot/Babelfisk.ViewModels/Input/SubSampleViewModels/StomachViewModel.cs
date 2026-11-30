using Anchor.Core;
using Babelfisk.BusinessLogic;
using Babelfisk.BusinessLogic.DataInput;
using Babelfisk.Entities;
using Babelfisk.Entities.Sprattus;
using Microsoft.Practices.Prism.Commands;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.ServiceModel;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Babelfisk.ViewModels.Input
{
    public class StomachViewModel : AViewModel
    {
        private int _intAnimalId;
        private Animal _animal;
        private AnimalInfo _animalInfo;
        private List<DFUPerson> _lstDFUPersons;
        private List<L_StomachStatus> _lstStomachStatuses;
        private List<StomachItem> _lstAllStomachs;
        private ObservableCollection<StomachItem> _lstStomachs;
        private SubSampleViewModel _parent;
        private SpeciesListViewModel _speciesListViewModel;
        private int _intSpeciesListId;
        private SubSampleType _enmSubSampleType;
        private List<L_LengthMeasureUnit> _lstLengthMeasureUnits;
        private List<L_LengthMeasureType> _lstLengthMeasureTypes;
        private List<L_DigestionStage> _lstDigestionStages;
        private List<L_SpeciesGroup> _lstSpeciesGroups;
        private List<L_Species> _lstSpecies;

        private ColumnVisibilityViewModel _vmColumnVisibility;

        private DelegateCommand _cmdSave;
        private DelegateCommand _cmdClose;
        private DelegateCommand _cmdShowSF;
        private DelegateCommand<StomachItem> _cmdRemoveRow;
        private DelegateCommand _cmdRemoveAllRows;

        private string _strLastErrorProperty = null;
        private string _strLastErrorMsg = null;


        #region Properties

        public bool HasEditingRights
        {
            get
            {
                return User != null && User.HasTask(SecurityTask.ModifyData);
            }
        }

        public override bool HasUnsavedData
        {
            get
            {
                if (!HasEditingRights)
                    return false;

                return IsDirty || (_lstAllStomachs != null && _lstAllStomachs.Any(x => x.HasUnsavedData));
            }
        }

        public Animal Animal
        {
            get { return _animal; }
            private set
            {
                _animal = value;
                RaisePropertyChanged(() => Animal);
                RaisePropertyChanged(() => WeightInGrams);
            }
        }

        public decimal? WeightInGrams
        {
            get
            {
                if (_animal == null)
                    return null;
                return _animal.weight.HasValue ? new Nullable<decimal>(_animal.weight.Value * 1000) : null;
            }
        }

        public AnimalInfo AnimalInfo
        {
            get { return _animalInfo; }
            private set
            {
                _animalInfo = value;
                RaisePropertyChanged(() => AnimalInfo);
                RaisePropertyChanged(() => StomachStatusSecondEvaluationId);
                RaisePropertyChanged(() => StomachHandlerId);
            }
        }

        public int? StomachStatusSecondEvaluationId
        {
            get { return _animalInfo == null ? null : _animalInfo.stomachStatusSecondEvaluationId; }
            set
            {
                _animalInfo.stomachStatusSecondEvaluationId = value;
                IsDirty = true;
                RaisePropertyChanged(() => StomachStatusSecondEvaluationId);
            }
        }

        public int? StomachHandlerId
        {
            get { return _animalInfo == null ? null : _animalInfo.stomachHandlerId; }
            set
            {
                _animalInfo.stomachHandlerId = value;
                IsDirty = true;
                RaisePropertyChanged(() => StomachHandlerId);
            }
        }

        public List<DFUPerson> DFUPersons
        {
            get { return _lstDFUPersons == null ? null : _lstDFUPersons.ToList(); }
            private set
            {
                _lstDFUPersons = value;
                RaisePropertyChanged(() => DFUPersons);
            }
        }

        public List<L_StomachStatus> StomachStatuses
        {
            get { return _lstStomachStatuses == null ? null : _lstStomachStatuses.ToList(); }
            private set
            {
                _lstStomachStatuses = value;
                RaisePropertyChanged(() => StomachStatuses);
            }

        }

        public ObservableCollection<StomachItem> Stomachs
        {
            get { return _lstStomachs; }
            private set
            {
                _lstStomachs = value;
                RaisePropertyChanged(() => Stomachs);
            }
        }

        public SubSampleViewModel Parent
        {
            get { return _parent; }
        }

        public List<L_LengthMeasureUnit> LengthMeasureUnits
        {
            get { return _lstLengthMeasureUnits == null ? null : _lstLengthMeasureUnits.ToList(); }
            private set
            {
                _lstLengthMeasureUnits = value;
                RaisePropertyChanged(() => LengthMeasureUnits);
            }
        }

        public List<L_LengthMeasureType> LengthMeasureTypes
        {
            get { return _lstLengthMeasureTypes == null ? null : _lstLengthMeasureTypes.ToList(); }
            private set
            {
                _lstLengthMeasureTypes = value;
                RaisePropertyChanged(() => LengthMeasureTypes);
            }
        }

        public List<L_DigestionStage> DigestionStages
        {
            get { return _lstDigestionStages == null ? null : _lstDigestionStages.ToList(); }
            private set
            {
                _lstDigestionStages = value;
                RaisePropertyChanged(() => DigestionStages);
            }
        }

        public List<L_SpeciesGroup> SpeciesGroups
        {
            get { return _lstSpeciesGroups == null ? null : _lstSpeciesGroups.ToList(); }
            private set
            {
                _lstSpeciesGroups = value;
                RaisePropertyChanged(() => SpeciesGroups);
            }
        }

        public List<L_Species> Species
        {
            get { return _lstSpecies == null ? null : _lstSpecies.ToList(); }
            private set
            {
                _lstSpecies = value;
                RaisePropertyChanged(() => Species);
            }
        }

        public string Title
        {
            get
            {
                return String.Format("Maveindhold for fisk nr. {0}.", _intAnimalId);
            }
        }

        public ColumnVisibilityViewModel ColumnVisibility
        {
            get { return _vmColumnVisibility; }
            private set
            {
                _vmColumnVisibility = value;
                RaisePropertyChanged(() => ColumnVisibility);
                RaisePropertyChanged(() => HasColumnVisibility);
            }
        }

        public bool HasColumnVisibility
        {
            get { return _vmColumnVisibility != null; }
        }

        public String ColumnVisibilityAny
        {
            get { return "Any"; }
        }

        #endregion


        public StomachViewModel(int intAnimalId, SubSampleViewModel parent)
        {
            _intAnimalId = intAnimalId;
            _parent = parent;

            //The parent is disposed when this view is shown, so keep what is needed to show it again.
            _speciesListViewModel = parent.SpeciesListViewModel;
            _intSpeciesListId = parent.SpeciesListId;
            _enmSubSampleType = parent.SubSampleType;

            try
            {
                ColumnVisibility = new ColumnVisibilityViewModel(ColumnVisibilityAny, "Stomach", ColumnVisibilityChanged);
                ColumnVisibility.WindowTitle = string.Format("Viste kolonner");
            }
            catch (Exception e)
            {
                Anchor.Core.Loggers.Logger.LogError(e);
            }

            InitializeAsync();

            RegisterToKeyDown();
        }


        #region Initialize methods

        private Task InitializeAsync()
        {
            IsLoading = true;
            return Task.Factory.StartNew(() => Initialize()).ContinueWith(t => new Action(() => { IsLoading = false; }).Dispatch());
        }


        private void Initialize()
        {
            try
            {
                var manInput = new DataInputManager();
                var manLookup = new LookupManager();

                var a = manInput.GetEntity<Animal>(_intAnimalId, "AnimalInfo", "Stomachs");

                AnimalInfo ai;

                if (a.AnimalInfo != null && a.AnimalInfo.Count > 0)
                {
                    if (a.AnimalInfo.Count > 1)
                        throw new ApplicationException("More than one AnimalInfo record was found to an Animal (which should not be possible). Please contact an administrator and report the problem.");
                    ai = a.AnimalInfo.FirstOrDefault();
                }
                else
                    ai = new AnimalInfo();

                var lstStomachEntities = a.Stomachs.OrderBy(x => x.preyNum).ToList();

                var lv = new LookupDataVersioning();

                var lstDFUPersons = manLookup.GetLookups(typeof(DFUPerson), lv).OfType<DFUPerson>().OrderBy(x => x.UIDisplay).ToList();
                var lstStomachStatus = manLookup.GetLookups(typeof(L_StomachStatus), lv).OfType<L_StomachStatus>().Where(x => x.showInStomach == true).OrderBy(x => x.UIDisplay).ToList();
                var lstLengthMeasureUnits = manLookup.GetLookups(typeof(L_LengthMeasureUnit), lv).OfType<L_LengthMeasureUnit>().OrderBy(x => x.UIDisplay).ToList();
                var lstLengthMeasureTypes = manLookup.GetLookups(typeof(L_LengthMeasureType), lv).OfType<L_LengthMeasureType>().OrderBy(x => x.num).ThenBy(x => x.UIDisplay).ToList();
                var lstDigestionStages = manLookup.GetLookups(typeof(L_DigestionStage), lv).OfType<L_DigestionStage>().OrderBy(x => x.num).ThenBy(x => x.UIDisplay).ToList();
                var lstSpeciesGroups = manLookup.GetLookups(typeof(L_SpeciesGroup), lv).OfType<L_SpeciesGroup>().OrderBy(x => x.UIDisplay).ToList();
                var lstSpecies = manLookup.GetLookups(typeof(L_Species), lv).OfType<L_Species>().OrderBy(x => x.speciesCode).ToList();

                //Assign UI properties
                new Action(() =>
                {
                    DFUPersons = lstDFUPersons;
                    StomachStatuses = lstStomachStatus;
                    LengthMeasureUnits = lstLengthMeasureUnits;
                    LengthMeasureTypes = lstLengthMeasureTypes;
                    DigestionStages = lstDigestionStages;
                    SpeciesGroups = lstSpeciesGroups;
                    Species = lstSpecies;

                    //Assign AnimalInfo after the lookup lists, so the dropdowns do not clear its values when their lists are replaced on reload.
                    Animal = a;
                    AnimalInfo = ai;

                    _lstAllStomachs = lstStomachEntities.Select(s => new StomachItem(this, s)).ToList();
                    Stomachs = new ObservableCollection<StomachItem>(_lstAllStomachs);

                    SyncNewRows();

                    IsDirty = false;
                }).Dispatch();
            }
            catch (Exception e)
            {
                if (e is TimeoutException || e is EndpointNotFoundException)
                    DispatchMessageBox("Det var ikke muligt at oprette forbindelse til databasen.");
                else
                    DispatchMessageBox("En uventet fejl opstod. " + e.Message);
            }
        }

        #endregion


        private void ColumnVisibilityChanged(List<Babelfisk.BusinessLogic.Settings.DataGridColumnSettings> cs)
        {
            //Refresh ColumnVisibilityAny since it is bound to all columns, forcing their visibility to be refreshed
            RaisePropertyChanged(() => ColumnVisibilityAny);
        }


        public L_Species GetSpecies(string strSpeciesCode)
        {
            if (string.IsNullOrEmpty(strSpeciesCode) || _lstSpecies == null)
                return null;

            return _lstSpecies.Where(x => x.speciesCode == strSpeciesCode).FirstOrDefault();
        }


        public void SyncNewRows()
        {
            //Add new rows to the bottom of the grid so there will always be some.
            int intWantedNewRows = 4;
            int intExistingNewRowsCount = 0;
            if (_lstStomachs.Count > 0)
            {
                for (int i = _lstStomachs.Count - 1; i >= 0; i--)
                {
                    if (!_lstStomachs[i].HasUnsavedData && _lstStomachs[i].IsNew)
                        intExistingNewRowsCount++;
                    else
                        break;
                }
            }

            for (int i = intExistingNewRowsCount; i < intWantedNewRows; i++)
            {
                var itm = GetNewStomachItem();

                _lstAllStomachs.Add(itm);
                Stomachs.Add(itm);
            }

            RecheckAndAssignPreyNum();
        }


        private StomachItem GetNewStomachItem()
        {
            int intNewPreyNum = _lstStomachs.Select(x => x.PreyNum).DefaultIfEmpty().Max() + 1;

            var s = new Stomach();
            s.animalId = _intAnimalId;
            s.preyNum = intNewPreyNum;

            var item = new StomachItem(this, s);

            item.IsNew = true;

            return item;
        }


        private void RecheckAndAssignPreyNum()
        {
            List<StomachItem> lst = new List<StomachItem>();
            foreach (var i in Stomachs.ToList())
            {
                if (i.IsNew && !i.HasUnsavedData)
                    lst.Add(i);
                else
                    lst.Clear();
            }

            int intPreyNum = _lstAllStomachs.Where(x => !x.IsDeleted && !(x.IsNew && !x.HasUnsavedData)).Select(x => x.PreyNum).DefaultIfEmpty().Max();

            for (int i = 0; i < lst.Count; i++)
            {
                intPreyNum = intPreyNum + 1;

                if (!lst[i].PreyNum.Equals(intPreyNum))
                    lst[i].PreyNum = intPreyNum;
            }
        }


        #region Sorting Methods

        public void Sort(string strSortMemberPath, ListSortDirection? direction)
        {
            ObservableCollection<StomachItem> source = _lstStomachs;

            if (_lstStomachs == null)
                return;

            for (int i = source.Count - 1; i >= 0; i--)
            {
                var row = source[i];
                //Ignore new empty rows
                if (row.IsNew && !row.HasUnsavedData)
                    continue;

                for (int j = 1; j <= i; j++)
                {
                    var row1 = source[j - 1];
                    var row2 = source[j];

                    var value1 = GetRowValue(strSortMemberPath, row1) as IComparable;
                    var value2 = GetRowValue(strSortMemberPath, row2) as IComparable;

                    int sortResult = 0;

                    if (value2 != null)
                        sortResult = ((value1 == null) ? 1 : value1.CompareTo(value2));

                    sortResult = direction == ListSortDirection.Ascending ? sortResult * 1 : sortResult * -1;

                    if (sortResult > 0)
                    {
                        // Position the item correctly
                        source.Move(j - 1, j);
                    }
                }
            }
        }

        private object GetRowValue(string strProperty, object obj)
        {
            var prop = obj.GetType().GetProperty(strProperty, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);

            if (prop != null)
                return prop.GetValue(obj, new object[] { });
            else
                return null;
        }

        #endregion


        #region Remove Command

        public DelegateCommand<StomachItem> RemoveCommand
        {
            get
            {
                if (_cmdRemoveRow == null)
                    _cmdRemoveRow = new DelegateCommand<StomachItem>(param => RemoveItem(param));

                return _cmdRemoveRow;
            }
        }


        private void RemoveItem(StomachItem item, bool blnShowWarning = true)
        {
            if (item == null)
                return;

            //Show confirmation message if row to remove is an existing db value.
            if (item.StomachEntity.ChangeTracker.State != ObjectState.Added)
            {
                if (blnShowWarning)
                {
                    var res = AppRegionManager.ShowMessageBox("Er du sikker på du vil fjerne den valgte række", System.Windows.MessageBoxButton.YesNo);

                    if (res == System.Windows.MessageBoxResult.No)
                        return;
                }

                item.MarkAsDeleted();
                Stomachs.Remove(item);
                IsDirty = true;
            }
            else
            {
                _lstAllStomachs.Remove(item);
                Stomachs.Remove(item);

                IsDirty = true;
            }

            SyncNewRows();
        }


        public DelegateCommand RemoveAllCommand
        {
            get { return _cmdRemoveAllRows ?? (_cmdRemoveAllRows = new DelegateCommand(RemoveAllItems)); }
        }


        private void RemoveAllItems()
        {
            var lst = Stomachs.Where(x => !(x.IsNew && !x.HasUnsavedData)).ToList();

            if (lst.Count == 0)
                return;

            var res = AppRegionManager.ShowMessageBox("Er du sikker på du vil slette alle rækker?", System.Windows.MessageBoxButton.YesNo);

            if (res == System.Windows.MessageBoxResult.No)
                return;

            foreach (var item in lst)
                RemoveItem(item, false);
        }

        #endregion


        #region Save Command

        public DelegateCommand SaveCommand
        {
            get { return _cmdSave ?? (_cmdSave = new DelegateCommand(() => ValidateAndSaveAsync())); }
        }


        /// <summary>
        /// Validate and save changes to database.
        /// </summary>
        private void ValidateAndSaveAsync()
        {
            if (!HasEditingRights)
            {
                AppRegionManager.ShowMessageBox("Du har ikke rettigheder til at gemme eventuelle ændringer.");
                return;
            }

            //Validate rows
            string strError = GetRowErrors();

            //If errors are found, abort saving and show error message.
            if (strError != null)
            {
                DispatchMessageBox("Der er fundet fejl på siden (felter markeret med rødt). Hold musen over et rødt felt for at læse mere om fejlen.");
                return;
            }

            IsLoading = true;
            Task.Factory.StartNew(ValidateAndSave).ContinueWith(t => new Action(() => IsLoading = false).Dispatch());
        }


        private string GetRowErrors()
        {
            string strError = null;

            if (!HasUnsavedData)
                return strError;

            ValidateAllProperties();

            if (HasErrors)
                strError = Error;

            foreach (var itm in Stomachs.ToList())
            {
                if (!itm.HasUnsavedData)
                    continue;

                itm.ValidateAllProperties();

                if (itm.HasErrors && strError == null)
                    strError = itm.Error;
            }

            return strError;
        }


        private void ValidateAndSave()
        {
            try
            {
                var man = new DataInputManager();

                var lst = _lstAllStomachs.Where(x => x.IsDeleted || (x.HasUnsavedData && x.StomachEntity.ChangeTracker.State != ObjectState.Unchanged))
                                         .Select(x => x.StomachEntity)
                                         .ToList();

                AnimalInfo ai = _animalInfo.ChangeTracker.State != ObjectState.Unchanged ? _animalInfo : null;

                //If no changes are recorded, show message saying so, and abort calling webservice.
                if (lst.Count == 0 && ai == null)
                {
                    new Action(() => IsDirty = false).Dispatch();
                    DispatchMessageBox("Der var ingen tilføjelser/ændringer at gemme.");
                    return;
                }

                var res = man.SaveStomachs(_animal.subSampleId, _intAnimalId, ai, lst);

                if (res.DatabaseOperationStatus != DatabaseOperationStatus.Successful)
                {
                    DispatchMessageBox("En uventet fejl opstod. " + res.Message);
                    return;
                }
                else
                {
                    //Initialize control again (reloading data from db)
                    Initialize();

                    Babelfisk.ViewModels.Security.BackupManager.Instance.Backup();
                }
            }
            catch (Exception e)
            {
                DispatchMessageBox(String.Format("En uventet fejl opstod. {0}", e.Message));
                Anchor.Core.Loggers.Logger.LogError(e);
            }
        }

        #endregion

        #region Show Single Fish Command


        public DelegateCommand ShowSFCommand
        {
            get { return _cmdShowSF ?? (_cmdShowSF = new DelegateCommand(ShowSF)); }
        }


        private void ShowSF()
        {
            SpeciesListViewModel.ShowSF(_intSpeciesListId, _enmSubSampleType, _speciesListViewModel);
        }


        #endregion

        #region Close Command

        public DelegateCommand CloseCommand
        {
            get { return _cmdClose ?? (_cmdClose = new DelegateCommand(() => CloseViewModel())); }
        }


        private void CloseViewModel()
        {
            //Redirect to start view.
            Menu.MainMenuViewModel.ShowStart();
        }

        #endregion


        #region Validation methods

        public override void ValidateAllProperties(bool blnRefreshProperties = false, bool raisePropertyChangedOnProperties = true)
        {
            _strLastErrorProperty = _strLastErrorMsg = null;

            base.ValidateAllProperties(true, raisePropertyChangedOnProperties);
        }


        protected override string ValidateField(string strFieldName)
        {
            string strError = null;

            if (_blnValidate)
            {
                switch (strFieldName)
                {
                    case "StomachStatusSecondEvaluationId":
                        if (!StomachStatusSecondEvaluationId.HasValue)
                            strError = "Angiv venligst mavestatus.";
                        break;

                    case "StomachHandlerId":
                        if (!StomachHandlerId.HasValue)
                            strError = "Angiv venligst maveoparbejder.";
                        break;
                }

                //Save the property name of the property raising the error
                if (strError != null)
                {
                    _strLastErrorProperty = strFieldName;
                    _strLastErrorMsg = strError;
                }
            }
            //If this is a normal error check, return the same error as found during the manual error check if the
            //property being checked is the same as the property checked during the manual error checking.
            else if (_strLastErrorProperty == strFieldName)
            {
                return _strLastErrorMsg;
            }

            return strError;
        }

        #endregion


        protected override void GlobelPreviewKeyDown(System.Windows.Input.KeyEventArgs e)
        {
            //Save on Ctrl + S
            if (HasEditingRights
                && ((e.Key == System.Windows.Input.Key.S && Keyboard.Modifiers == ModifierKeys.Control) || ((e.SystemKey == Key.G || e.Key == Key.G) && (Keyboard.Modifiers == ModifierKeys.Alt || Keyboard.IsKeyDown(Key.RightAlt) || Keyboard.IsKeyDown(Key.LeftAlt))))
                )
                ValidateAndSaveAsync();
        }
    }
}
