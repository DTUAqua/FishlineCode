using Babelfisk.Entities.Sprattus;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Babelfisk.Entities.Sprattus
{
    public partial class L_SpeciesGroup : ILookupEntity, IComparable
    {
        public string Id
        {
            get { return this.L_speciesGroupId.ToString(); }
        }

        public string FilterValue
        {
            get
            {
                return String.Format("{0} {1}", this.speciesGroup, this.description);
            }
        }


        public string DefaultSortValue
        {
            get { return FilterValue; }
        }


        public string UIDisplay
        {
            get { return this.speciesGroup; }
        }


        public override bool Equals(object obj)
        {
            L_SpeciesGroup other = obj as L_SpeciesGroup;

            if (other == null)
                return false;

            return this.L_speciesGroupId == other.L_speciesGroupId &&
                (speciesGroup == null ? other.speciesGroup == null : this.speciesGroup.Equals(other.speciesGroup)) &&
                (this.description == null ? other.description == null : this.description.Equals(other.description))
                ;
        }


        public int CompareTo(object obj)
        {
            L_SpeciesGroup other = obj as L_SpeciesGroup;

            if (other == null)
                return -1;

            return this.UIDisplay.CompareTo(other.UIDisplay);
        }

        public void BeforeSave()
        {
        }


        public string GetErrors(List<ILookupEntity> lst)
        {
            if (string.IsNullOrWhiteSpace(speciesGroup))
                return "Angiv venligst artsgruppe.";

            if (speciesGroup.Length > 100)
                return "Artsgruppen må kun bestå af 100 tegn.";

            if (description != null && description.Length > 500)
                return "Beskrivelse må kun bestå af 500 tegn.";

            if (lst.OfType<L_SpeciesGroup>().Where(x => (x.L_speciesGroupId != L_speciesGroupId || (this.ChangeTracker.State == ObjectState.Added && x != this)) && x.speciesGroup.Equals(speciesGroup, StringComparison.InvariantCultureIgnoreCase)).Count() > 0)
                return string.Format("En række med artsgruppe '{0}' eksisterer allerede.", speciesGroup);

            return null;
        }


        /// <summary>
        /// IFilteredComboboxMultiItem interface property
        /// </summary>
        public string[] CompareValues
        {
            get { return new string[1] { this.speciesGroup }; }
        }

        public void NewLookupCreated()
        {
        }
    }
}
