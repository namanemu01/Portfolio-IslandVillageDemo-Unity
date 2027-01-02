using System;
using System.IO;
using Island.Domain.Housing;
using UnityEngine;
using Admission = Island.Domain.Housing.HousingRoster.Admission;

static class HousingCases
{
    [Serializable]
    sealed class Data
    {
        public HousingRoster.Resident[] people;
    }

    static void Check(bool result,string message)
    {
        if (!result) throw new Exception("Housing: "+message);
    }

    static HousingRoster Reload(HousingRoster roster)
    {
        string json=JsonUtility.ToJson(new Data { people=roster.Capture() });
        return HousingRoster.Restore(roster.HasHut,JsonUtility.FromJson<Data>(json).people);
    }

    static void Reject(HousingRoster.Resident[] people)
    {
        try { HousingRoster.Restore(true,people); }
        catch (InvalidDataException) { return; }
        throw new Exception("Invalid housing snapshot accepted");
    }

    public static void Run()
    {
        const string hut=HousingRoster.FirstHut;
        foreach (bool first in new[]{true,false})
        {
            var r=HousingRoster.StartCamp();
            Check(r.Capacity==2 && r.Housed==2 && r.CanWork("R1") && r.CanWork("R2"),"initial camp");
            if (first)
            {
                Check(r.CompleteHut() && !r.CompleteHut(),"duplicate completion");
                Check(r.Population==2 && r.Capacity==3 && r.Admit("R3",hut,0)==Admission.UnknownResident,"empty bed");
            }
            Check(r.Rescue("R3",true) && !r.Rescue("R3",false),"duplicate rescue");
            r=Reload(r);
            Check(r.Waiting==1 && !r.CanWork("R3") && r.Admit("R3","mat-1",0)==Admission.Occupied,"waiting");
            if (!first)
            {
                Check(r.Admit("R3",hut,0)==Admission.MissingBed,"unfinished home");
                r.CompleteHut();
            }
            Check(!r.CanWork("R3") && r.Admit("R3",hut,0)==Admission.Assigned,"manual admission");
            r=Reload(r);
            Check(r.Admit("R3",hut,0)==Admission.AlreadyHome && r.CanWork("R3") &&
                r.Housed==3 && r.Waiting==0 && r.Population==3,"one worker");
            Check(r.Admit("R1",hut,0)==Admission.Occupied && r.CanWork("R1"),"retain original bed");
            var bad=r.Capture();
            bad[2].id="R1";
            Reject(bad);
            bad=r.Capture();
            bad[2].home="mat-2";
            Reject(bad);
            bad=r.Capture();
            bad[2].bed=1;
            Reject(bad);
            Debug.Log($"B2 HOUSING hutFirst={first} housed={r.Housed} waiting={r.Waiting} R3={r.CanWork("R3")}");
        }
        var family=HousingRoster.StartCamp();
        family.CompleteHut();
        Check(family.Rescue("R4",false) && family.Admit("R4",hut,0)==Admission.Assigned &&
            !Reload(family).CanWork("R4"),"child cannot work");
        Debug.Log("B2 HOUSING duplicate IDs, occupied beds, invalid slots and age checks OK");
    }
}
