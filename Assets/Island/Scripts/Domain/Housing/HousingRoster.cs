using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Island.Domain.Housing
{
    // The first camp has two mats and one movable one-bed house.
    // A bed belongs to the same home even when its entrance or position changes.
    public sealed class HousingRoster
    {
        public const string FirstHut = "hut-1";
        public enum Admission { Assigned, AlreadyHome, UnknownResident, MissingBed, Occupied }

        [Serializable]
        public struct Resident
        {
            public string id, home;
            public int bed;
            public bool adult;
        }

        readonly List<Resident> people = new List<Resident>();
        readonly HashSet<(string home, int bed)> beds = new HashSet<(string, int)>();
        public int Capacity => beds.Count;
        public int Population => people.Count;
        public int Housed => people.Count(p => !string.IsNullOrEmpty(p.home));
        public int Waiting => Population-Housed;
        public bool HasHut => beds.Contains((FirstHut,0));

        HousingRoster() { }

        public static HousingRoster StartCamp()
        {
            return Restore(false,new[] {
                new Resident { id="R1", home="mat-1", adult=true },
                new Resident { id="R2", home="mat-2", adult=true }
            });
        }

        public bool CompleteHut() => beds.Add((FirstHut,0));

        public bool Rescue(string id,bool adult)
        {
            if (string.IsNullOrWhiteSpace(id) || people.Exists(p=>p.id==id)) return false;
            people.Add(new Resident { id=id, bed=-1, adult=adult });
            return true;
        }

        public Admission Admit(string id,string home,int bed)
        {
            int index = people.FindIndex(p=>p.id==id);
            if (index<0) return Admission.UnknownResident;
            if (!beds.Contains((home,bed))) return Admission.MissingBed;
            var person = people[index];
            if (person.home==home && person.bed==bed) return Admission.AlreadyHome;
            if (people.Exists(p=>p.home==home && p.bed==bed)) return Admission.Occupied;
            person.home=home;
            person.bed=bed;
            people[index]=person;
            return Admission.Assigned;
        }

        public bool CanWork(string id) => people.Exists(p=>p.id==id && p.adult && !string.IsNullOrEmpty(p.home));
        public Resident[] Capture() => people.ToArray();

        public static HousingRoster Restore(bool complete,Resident[] snapshot)
        {
            if (snapshot==null) throw new InvalidDataException("Missing residents");
            var result = new HousingRoster();
            result.beds.Add(("mat-1",0));
            result.beds.Add(("mat-2",0));
            if (complete) result.CompleteHut();
            foreach (var p in snapshot)
            {
                if (!result.Rescue(p.id,p.adult)) throw new InvalidDataException("Invalid resident ID");
                if (string.IsNullOrEmpty(p.home) ? p.bed!=-1 :
                    result.Admit(p.id,p.home,p.bed)!=Admission.Assigned)
                    throw new InvalidDataException("Invalid or duplicate bed");
            }
            return result;
        }
    }
}
