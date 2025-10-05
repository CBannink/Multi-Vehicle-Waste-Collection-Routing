using System;
using System.Diagnostics;

namespace grote_opdracht
{
    //The add operation adds a random stop that has not yet been added to the schedule to a random run in a random route 
    public class Add : Operation
    {
        protected override bool Perform(Predicate<double> accept, Schedule schedule)
        {
            // alles in de route
            if (schedule.ToeTeVoegen.Length == 0) return false;
            int idx = schedule.ToeTeVoegen.RandomIndex();
            Order o = schedule.ToeTeVoegen[idx];
            Span<Route> routes = new Route[4]; // Max frequenty
            Span<Stop> insertAfter = new Stop[4];
            int count = o.Stops.Length;
            switch (count) //this switch finds which days a stop can be added to
            {
                case 1:
                    routes[0] = schedule.Routes[Program.Random.Next(5), Program.Random.Next(2)];
                    break;
                case 2:
                    int shift = Program.Random.Next(2);
                    routes[0] = schedule.Routes[shift, Program.Random.Next(2)];
                    routes[1] = schedule.Routes[shift + 3, Program.Random.Next(2)];
                    break;
                case 3:
                    routes[0] = schedule.Routes[0, Program.Random.Next(2)];
                    routes[1] = schedule.Routes[2, Program.Random.Next(2)];
                    routes[2] = schedule.Routes[4, Program.Random.Next(2)];
                    break;
                case 4:
                    int skip = Program.Random.Next(5);
                    for (int i = 0, j = 0; i < 5; i++)
                        if (skip != i)
                        {
                            routes[j] = schedule.Routes[j, Program.Random.Next(2)];
                            j++;
                        }
                    break;
            }

            // Calculate delta time and deltascore for each stop.
            int deltaScore = 0;
            int deltaCapPenalty = 0;
            int deltaTimePenalty = 0;
            int[] deltaTijdInidivueel = new int[count];
            int deltatijdtotaal = 0;
            Run[] SaveRandomRuns = new Run[count];
            for (int i = 0; i < count; i++) //for each stop, we compute capacity, time and penalty differences if we should add it
            {
                Stop newStop = o.Stops[i];
                SaveRandomRuns[i] = routes[i].Runs.GetRandom();
                bool b = SaveRandomRuns[i].IsEmpty;
                insertAfter[i] = SaveRandomRuns[i].Content.GetRandom();
                int deltatijd = DeltaTijd(newStop, insertAfter[i], SaveRandomRuns[i]);
                deltaTijdInidivueel[i] = deltatijd;
                deltatijdtotaal += deltaTijdInidivueel[i];
                deltaCapPenalty += DeltaCapPenalty(newStop, SaveRandomRuns[i]);
                deltaTimePenalty += DeltaTimePenalty(routes[i], deltaTijdInidivueel[i]);
                deltaScore += DeltaScore(deltaTijdInidivueel[i], newStop);
            }
            //check if our annealing accepts the result
            if (!accept(deltaScore + deltaCapPenalty * Program.CapacityPenalty + deltaTimePenalty * Program.TimePenalty)) return false;

            for (int i = 0; i < count; i++)//if we accept the result, perform the actual adding operation by adding/changing pointers for each stop
            {
                Stop position = insertAfter[i];
                Stop newStop = o.Stops[i];
                if (SaveRandomRuns[i].Content.Length == 0)//empty run
                {
                    SaveRandomRuns[i].First = newStop;
                    SaveRandomRuns[i].Last = newStop;
                    newStop.Next = SaveRandomRuns[i].Next?.First;
                    if (SaveRandomRuns[i].Next != null && SaveRandomRuns[i].Next.First != null) SaveRandomRuns[i].Next.First.Prev = newStop;
                    if (SaveRandomRuns[i].Prev != null && SaveRandomRuns[i].Prev.Last != null) SaveRandomRuns[i].Prev.Last.Next = newStop;
                    newStop.Prev = SaveRandomRuns[i].Prev?.Last;
                }

                else
                {
                    if (position.Next != null)
                        position.Next.Prev = newStop;
                    newStop.Next = position.Next;
                    position.Next = newStop;
                    newStop.Prev = position;
                    if (position == SaveRandomRuns[i].Last) SaveRandomRuns[i].Last = newStop; // we change the last
                }


                routes[i].Tijd += deltaTijdInidivueel[i]; //adjust time after addition
                newStop.Run = SaveRandomRuns[i]; //set segment pointer of newStop to segment Stop is added to
                SaveRandomRuns[i].Capacity += newStop.TotaalVolume; //adjust volume, addition so capacity left goes down   
                SaveRandomRuns[i].Content.Put(newStop);

            }
            // Note: maar een keertje doen anders verwijderen we te veel
            schedule.ToeTeVoegen.RemoveIndex(idx); //Stop is daadwerkelijk toegevoegd, dus verwijder Stop uit nog toe te voegen lijst
            //Console.WriteLine("add");
            schedule.Score += deltaScore;
            schedule.TimePenalty += deltaTimePenalty;
            schedule.CapacityPenalty += deltaCapPenalty;
            return true;
        }

        public int DeltaTijd(Stop NewStop, Stop InsertAfter, Run run) //call function with the matrixid of order item that you want to insert and with a random generated int to replace it on inthis location
        {
            int Result = 0;

            // Run is empty: this means that the route is also empty.
            // then we need to add the route and also the emptying time
            // in this case InsertAfter is null aswell
            if (run.Last == null)
            {
                Result += Program.tijden[Program.DumpID, NewStop.MatrixID]; //new connection generated by insert
                Result += Program.tijden[NewStop.MatrixID, Program.DumpID];
                Result += Program.EmptyingTime;
            }
            else if (run.Last == InsertAfter)
            { // case of a dump
                Result -= Program.tijden[InsertAfter.MatrixID, Program.DumpID];//subtract the time because insertion makes this connection obsolete
                Result += Program.tijden[InsertAfter.MatrixID, NewStop.MatrixID]; //new connection generated by insert
                Result += Program.tijden[NewStop.MatrixID, Program.DumpID]; //new connection generated by insert
            }
            else
            {// all other cases.
                Result -= Program.tijden[InsertAfter.MatrixID, InsertAfter.Next.MatrixID];//subtract the time because insertion makes this connection obsolete
                Result += Program.tijden[InsertAfter.MatrixID, NewStop.MatrixID]; //new connection generated by insert
                Result += Program.tijden[NewStop.MatrixID, InsertAfter.Next.MatrixID]; //new connection generated by insert
            }
            Result += NewStop.LedigingsDuur; //add the emtpy time to the time
            return Result;
        }

        public int DeltaScore(int DeltaTijd, Stop NewStop) //the change in actual score is the change in time minus 3 times its LedigingsDuur
        {
            return DeltaTijd - 3 * NewStop.LedigingsDuur;
        }

        public int DeltaCapPenalty(Stop newStop, Run run)
        {
            int oldCapPenalty = Math.Max(0, run.Capacity - Program.Capacity);
            int newCapPenalty = Math.Max(0, run.Capacity + newStop.TotaalVolume - Program.Capacity);
            return newCapPenalty - oldCapPenalty;
        }

        public int DeltaTimePenalty(Route route, int deltaTijd)
        {
            int oldTimePenalty = Math.Max(0, route.Tijd - Program.MaxTijd);
            int newTimePenalty = Math.Max(0, route.Tijd + deltaTijd - Program.MaxTijd);
            return newTimePenalty - oldTimePenalty;
        }
    }
}