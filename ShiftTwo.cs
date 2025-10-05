using System;

namespace grote_opdracht
{
    //ShiftTwo shifts two stops, from two different days to two other different days
    class ShiftTwo
    {
        public static bool ShiftTwoDays(Stop stop, int Day, Schedule s, Predicate<double> accept)
        {
            int Deltares;
            int new1 = 0;
            int new2 = 0;
            Stop neighbour = new Stop(0, 0, 0, 0);
            if (stop.PointtoOrder.Stops[0] != stop) neighbour = stop.PointtoOrder.Stops[0]; //find neighbour
            if (stop.PointtoOrder.Stops[1] != stop) neighbour = stop.PointtoOrder.Stops[1];
            Run stoprun = stop.Run;
            Run neighrun = neighbour.Run;
            int stopcap = stop.TotaalVolume;
            int neighcap = neighbour.TotaalVolume;
            switch (Day) //find the days that should be shifted to e.g. stops on monday and thursday should be shifted to tuesday and friday
            {            //we add some form of randomness since stop's day value determines what day stop and its neighbour should be shifted to
                case 0:
                    {
                        new1 = 1; new2 = 4;
                        break;
                    }
                case 1:
                    {
                        new1 = 3; new2 = 0;
                        break;
                    }
                case 3:
                    {
                        new1 = 4; new2 = 1;
                        break;
                    }
                case 4:
                    {
                        new1 = 0; new2 = 3;
                        break;
                    }
            }

            Route newroute1 = s.Routes[new1, Program.Random.Next(2)]; //we assign two new routes, runs, stops tuples since we shift two stops
            Route newroute2 = s.Routes[new2, Program.Random.Next(2)];
            Run Randomrun1 = s.RandomRun(newroute1);
            Run Randomrun2 = s.RandomRun(newroute2);
            if (Randomrun1.Length == 0 || Randomrun2.Length == 0) return false;
            Stop ins1 = Randomrun1.Content.GetRandom();
            Stop ins2 = Randomrun2.Content.GetRandom();
            if (stop.Run.Content.Length == 1 || neighbour.Run.Content.Length == 1 || ins1.Run.Content.Length == 1 || ins2.Run.Content.Length == 1) return false;
            int Deltas1 = Shift.DeltaTijdRem(stop); //compute time difference for each shift
            int Deltas2 = Shift.DeltaTijdAdd(stop, ins1);
            int Deltan1 = Shift.DeltaTijdRem(neighbour);
            int Deltan2 = Shift.DeltaTijdAdd(neighbour, ins2);
            int deltaCapSPenalty = Shift.DeltaCapPenaltyOut(stoprun, Randomrun1, stopcap); //compute time/capacity penalty for each shift
            int deltaCapNPenalty = Shift.DeltaCapPenaltyOut(neighrun, Randomrun2, neighcap);
            int deltaTimeSPenalty = Shift.DeltaTimePenaltyBetweenDays(stop.LedigingsDuur, Deltas1, Deltas2, stoprun.Route, newroute1);
            int deltaTimeNPenalty = Shift.DeltaTimePenaltyBetweenDays(neighbour.LedigingsDuur, Deltan1, Deltan2, neighrun.Route, newroute2);
            Deltares = Deltas1 + Deltas2 + Deltan1 + Deltan2;
            if (accept(Deltares + (deltaCapSPenalty + deltaCapNPenalty) * Program.CapacityPenalty + (deltaTimeSPenalty + deltaTimeNPenalty) * Program.TimePenalty))
            {
                Randomrun1.Capacity += stopcap; //adjust capacities since we are shifting outside of a run
                Randomrun2.Capacity += neighcap;
                stoprun.Capacity -= stopcap;
                neighrun.Capacity -= neighcap;
                Shift.ShiftDif(stop, ins1, Deltas1, Deltas2, stoprun.Route, newroute1);
                Shift.ShiftDif(neighbour, ins2, Deltan1, Deltan2, neighrun.Route, newroute2);
                s.Score += Deltares; 
                s.TimePenalty += deltaTimeNPenalty;
                s.TimePenalty += deltaTimeSPenalty;
                s.CapacityPenalty += deltaCapNPenalty;
                s.CapacityPenalty += deltaCapSPenalty;
                return true;
            }

            return false;
        }
    }
}
