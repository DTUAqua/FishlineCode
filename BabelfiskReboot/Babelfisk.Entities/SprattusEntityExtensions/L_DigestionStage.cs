using Babelfisk.Entities.Sprattus;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Babelfisk.Entities.Sprattus
{
    public partial class L_DigestionStage : ILookupEntity, IComparable
    {
        public string Id
        {
            get { return this.L_digestionStageId.ToString(); }
        }

        public string FilterValue
        {
            get
            {
                return String.Format("{0} {1} {2}", this.num, this.digestionStage, this.description);
            }
        }


        public string DefaultSortValue
        {
            get { return FilterValue; }
        }


        public string UIDisplay
        {
            get
            {
                string str = "";

                if (num.HasValue)
                    str = num + " - ";

                str += this.digestionStage;

                //if(!string.IsNullOrWhiteSpace(description))
                //    str += " - " + description;

                return str;
            }
        }


        public override bool Equals(object obj)
        {
            L_DigestionStage other = obj as L_DigestionStage;

            if (other == null)
                return false;

            return this.L_digestionStageId == other.L_digestionStageId &&
                (digestionStage == null ? other.digestionStage == null : this.digestionStage.Equals(other.digestionStage)) &&
                (this.description == null ? other.description == null : this.description.Equals(other.description))
                ;
        }


        public int CompareTo(object obj)
        {
            L_DigestionStage other = obj as L_DigestionStage;

            if (other == null)
                return -1;

            return this.UIDisplay.CompareTo(other.UIDisplay);
        }

        public void BeforeSave()
        {
        }


        public string GetErrors(List<ILookupEntity> lst)
        {
            if (string.IsNullOrWhiteSpace(digestionStage))
                return "Angiv venligst kode.";

            if (digestionStage.Length > 25)
                return "Koden må kun bestå af 25 tegn.";

            if (description != null && description.Length > 500)
                return "Beskrivelse må kun bestå af 500 tegn.";

            if (lst.OfType<L_DigestionStage>().Where(x => (x.L_digestionStageId != L_digestionStageId || (this.ChangeTracker.State == ObjectState.Added && x != this)) && x.digestionStage.Equals(digestionStage, StringComparison.InvariantCultureIgnoreCase)).Count() > 0)
                return string.Format("En række med kode '{0}' eksisterer allerede.", digestionStage);

            return null;
        }

        public string[] CompareValues
        {
            get { return new string[2] { this.num.HasValue ? this.num.Value.ToString() : "", this.digestionStage }; }
        }

        public void NewLookupCreated()
        {
        }
    }
}
