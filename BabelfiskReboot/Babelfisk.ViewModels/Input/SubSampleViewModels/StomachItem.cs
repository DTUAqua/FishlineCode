using Babelfisk.Entities;
using Babelfisk.Entities.Sprattus;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Babelfisk.ViewModels.Input
{
    public class StomachItem : AViewModel
    {
        private Stomach _stomachEntity;

        private StomachViewModel _parent;

        private bool _blnNew = false;

        private int? _intPreySpeciesGroupId;


        #region Properties

        public Stomach StomachEntity
        {
            get { return _stomachEntity; }
        }

        public bool IsNew
        {
            get { return _blnNew; }
            set
            {
                _blnNew = value;
                RaisePropertyChanged(() => IsNew);
            }
        }

        public bool IsDeleted
        {
            get { return _stomachEntity.ChangeTracker.State == ObjectState.Deleted; }
        }

        public override bool HasUnsavedData
        {
            get
            {
                return IsDirty;
            }
        }

        public int PreyNum
        {
            get { return _stomachEntity.preyNum; }
            set
            {
                _stomachEntity.preyNum = value;
                RaisePropertyChanged(() => PreyNum);
            }
        }

        public int? PreySpeciesGroupId
        {
            get { return _intPreySpeciesGroupId; }
            set
            {
                _intPreySpeciesGroupId = value;

                var sp = _parent.GetSpecies(PreySpeciesCode);
                if (value.HasValue && sp != null && sp.preySpeciesGroupId != value)
                {
                    _stomachEntity.preySpeciesCode = null;
                    RaisePropertyChanged(() => PreySpeciesCode);
                    RaisePropertyChanged(() => PreySpecies);
                }

                IsDirty = true;
                RaisePropertyChanged(() => PreySpeciesGroupId);
                RaisePropertyChanged(() => PreySpeciesGroup);
                RaisePropertyChanged(() => SpeciesInGroup);
                RaisePropertyChanged(() => HasUnsavedData);
            }
        }

        public string PreySpeciesGroup
        {
            get
            {
                if (!_intPreySpeciesGroupId.HasValue || _parent.SpeciesGroups == null)
                    return null;

                var m = _parent.SpeciesGroups.Where(x => x.L_speciesGroupId == _intPreySpeciesGroupId.Value).FirstOrDefault();
                return m == null ? null : m.speciesGroup;
            }
        }

        public List<L_Species> SpeciesInGroup
        {
            get
            {
                if (_parent.Species == null)
                    return null;

                if (!_intPreySpeciesGroupId.HasValue)
                    return _parent.Species;

                return _parent.Species.Where(x => x.preySpeciesGroupId == _intPreySpeciesGroupId.Value).ToList();
            }
        }

        public string PreySpeciesCode
        {
            get { return _stomachEntity.preySpeciesCode; }
            set
            {
                _stomachEntity.preySpeciesCode = value;

                var sp = _parent.GetSpecies(value);
                if (!_intPreySpeciesGroupId.HasValue && sp != null && sp.preySpeciesGroupId.HasValue)
                {
                    _intPreySpeciesGroupId = sp.preySpeciesGroupId;
                    RaisePropertyChanged(() => PreySpeciesGroupId);
                    RaisePropertyChanged(() => PreySpeciesGroup);
                    RaisePropertyChanged(() => SpeciesInGroup);
                }

                SetLengthDefaults();

                IsDirty = true;
                RaisePropertyChanged(() => PreySpeciesCode);
                RaisePropertyChanged(() => PreySpecies);
                RaisePropertyChanged(() => HasUnsavedData);
            }
        }

        public string PreySpecies
        {
            get
            {
                var sp = _parent.GetSpecies(_stomachEntity.preySpeciesCode);
                return sp == null ? _stomachEntity.preySpeciesCode : sp.UIDisplay;
            }
        }

        public int? PreyDigestionStageId
        {
            get { return _stomachEntity.preyDigestionStageId; }
            set
            {
                _stomachEntity.preyDigestionStageId = value;
                IsDirty = true;
                RaisePropertyChanged(() => PreyDigestionStageId);
                RaisePropertyChanged(() => PreyDigestionStage);
                RaisePropertyChanged(() => HasUnsavedData);
            }
        }

        public string PreyDigestionStage
        {
            get
            {
                if (!_stomachEntity.preyDigestionStageId.HasValue || _parent.DigestionStages == null)
                    return null;

                var m = _parent.DigestionStages.Where(x => x.L_digestionStageId == _stomachEntity.preyDigestionStageId.Value).FirstOrDefault();
                return m == null ? null : m.digestionStage;
            }
        }

        public int? PreyNumber
        {
            get { return _stomachEntity.preyNumber; }
            set
            {
                _stomachEntity.preyNumber = value;
                IsDirty = true;
                RaisePropertyChanged(() => PreyNumber);
                RaisePropertyChanged(() => HasUnsavedData);
            }
        }

        public int? PreyLength
        {
            get { return _stomachEntity.preyLength; }
            set
            {
                _stomachEntity.preyLength = value;

                SetLengthDefaults();

                IsDirty = true;
                RaisePropertyChanged(() => PreyLength);
                RaisePropertyChanged(() => HasUnsavedData);
            }
        }

        public int? PreyLengthMeasureTypeId
        {
            get { return _stomachEntity.preyLengthMeasureTypeId; }
            set
            {
                _stomachEntity.preyLengthMeasureTypeId = value;
                IsDirty = true;
                RaisePropertyChanged(() => PreyLengthMeasureTypeId);
                RaisePropertyChanged(() => PreyLengthMeasureType);
                RaisePropertyChanged(() => HasUnsavedData);
            }
        }

        public string PreyLengthMeasureType
        {
            get
            {
                if (!_stomachEntity.preyLengthMeasureTypeId.HasValue || _parent.LengthMeasureTypes == null)
                    return null;

                var m = _parent.LengthMeasureTypes.Where(x => x.L_lengthMeasureTypeId == _stomachEntity.preyLengthMeasureTypeId.Value).FirstOrDefault();
                return m == null ? null : m.lengthMeasureType;
            }
        }

        public string PreyLengthMeasureUnit
        {
            get { return _stomachEntity.preyLengthMeasureUnit; }
            set
            {
                _stomachEntity.preyLengthMeasureUnit = value;
                IsDirty = true;
                RaisePropertyChanged(() => PreyLengthMeasureUnit);
                RaisePropertyChanged(() => HasUnsavedData);
            }
        }

        public decimal? PreyWeight
        {
            get { return _stomachEntity.preyWeight; }
            set
            {
                _stomachEntity.preyWeight = value;
                IsDirty = true;
                RaisePropertyChanged(() => PreyWeight);
                RaisePropertyChanged(() => HasUnsavedData);
            }
        }

        public string StomachRemark
        {
            get { return _stomachEntity.stomachRemark; }
            set
            {
                _stomachEntity.stomachRemark = value;
                IsDirty = true;
                RaisePropertyChanged(() => StomachRemark);
                RaisePropertyChanged(() => HasUnsavedData);
            }
        }

        #endregion


        public StomachItem(StomachViewModel parent, Stomach s)
        {
            _parent = parent;
            _stomachEntity = s;

            var sp = _parent.GetSpecies(s.preySpeciesCode);
            if (sp != null)
                _intPreySpeciesGroupId = sp.preySpeciesGroupId;
        }


        /// <summary>
        /// Default length measure unit to mm and length measure type to the standard length measure type of the species, when a length is entered.
        /// </summary>
        private void SetLengthDefaults()
        {
            if (!_stomachEntity.preyLength.HasValue)
                return;

            if (string.IsNullOrEmpty(_stomachEntity.preyLengthMeasureUnit))
            {
                _stomachEntity.preyLengthMeasureUnit = "mm";
                RaisePropertyChanged(() => PreyLengthMeasureUnit);
            }

            var sp = _parent.GetSpecies(_stomachEntity.preySpeciesCode);
            if (!_stomachEntity.preyLengthMeasureTypeId.HasValue && sp != null && sp.standardLengthMeasureTypeId.HasValue)
            {
                _stomachEntity.preyLengthMeasureTypeId = sp.standardLengthMeasureTypeId;
                RaisePropertyChanged(() => PreyLengthMeasureTypeId);
                RaisePropertyChanged(() => PreyLengthMeasureType);
            }
        }


        /// <summary>
        /// Mark stomach item as deleted.
        /// </summary>
        public void MarkAsDeleted()
        {
            if (IsNew)
                return;

            _stomachEntity.MarkAsDeleted();

            RaisePropertyChanged(() => HasUnsavedData);
        }


        #region Validation methods

        public override void ValidateAllProperties(bool blnRefreshProperties = false, bool raisePropertyChangedOnProperties = true)
        {
            _dicLastErrorMessages.Clear();

            base.ValidateAllProperties(true, raisePropertyChangedOnProperties);
        }


        protected override string ValidateField(string strFieldName)
        {
            string strError = null;

            if (_blnValidate)
            {
                switch (strFieldName)
                {
                    case "PreySpecies":
                        if (string.IsNullOrEmpty(PreySpeciesCode))
                            strError = "Angiv venligst bytteart.";
                        break;

                    case "PreyNumber":
                        if (PreyNumber.HasValue && PreyNumber.Value <= 0)
                            strError = "Antal må ikke være mindre end eller lig med 0.";
                        break;

                    case "PreyLength":
                        if (PreyLength.HasValue && PreyLength.Value <= 0)
                            strError = "Længde må ikke være mindre end eller lig med 0.";
                        break;

                    case "PreyLengthMeasureType":
                        if (PreyLength.HasValue && !PreyLengthMeasureTypeId.HasValue)
                            strError = "Angiv venligst længdemålingstype, når der er angivet en længde.";
                        break;

                    case "PreyLengthMeasureUnit":
                        if (PreyLength.HasValue && string.IsNullOrEmpty(PreyLengthMeasureUnit))
                            strError = "Angiv venligst længdeenhed, når der er angivet en længde.";
                        break;

                    case "PreyWeight":
                        if (!PreyWeight.HasValue)
                            strError = "Angiv venligst vægt (g).";
                        else if (PreyWeight.Value <= 0)
                            strError = "Vægt (g) må ikke være mindre end eller lig med 0.";
                        break;

                    case "StomachRemark":
                        if (StomachRemark != null && StomachRemark.Length > 250)
                            strError = "Bemærkning må kun bestå af 250 tegn.";
                        break;
                }

                //Save the property name of the property raising the error
                if (strError != null)
                {
                    if (_dicLastErrorMessages.ContainsKey(strFieldName))
                        _dicLastErrorMessages[strFieldName] = strError;
                    else
                        _dicLastErrorMessages.Add(strFieldName, strError);
                }
            }
            //If this is a normal error check, return the same error as found during the manual error check if the
            //property being checked is the same as the property checked during the manual error checking.
            else if (_dicLastErrorMessages.ContainsKey(strFieldName))
            {
                return _dicLastErrorMessages[strFieldName];
            }

            return strError;
        }

        private Dictionary<string, string> _dicLastErrorMessages = new Dictionary<string, string>();

        #endregion
    }
}
