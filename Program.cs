using System;
using System.Diagnostics;
using System.IO;
using System.Globalization;

namespace grote_opdracht
{
    //Program is the main class of our program
    //It reads our files, defines parameters and calls our annealing algorithm
    //Our annealing algorithm GenereerRoute finds new routes, and accepts or declines them according to a function
    public static class Program
    {
        public static int MaxMatrixID = 1099;
        public static int NumberOfOrders = 1177;
        public static int NumberOfNodes = 1233;
        public static int Capacity = 100000;
        public static int MaxTijd = 12 * 60 * 60 * 100;
        public static int DumpID = 287;
        public static int EmptyingTime = 30 * 60 * 100;
        public static int[,] afstanden = new int[MaxMatrixID, MaxMatrixID];
        // in hondertsten van secondes
        public static int[,] tijden = new int[MaxMatrixID, MaxMatrixID];
        public static double TShift = 20000;
        public static double TRemove = 2000;
        public static double TAdd = 60000;
        public static double alphaShift = 0.999999995;
        public static double alphaRemove = 0.999999998;
        public static double alphaAdd = 0.999999993;
        public static Random Random = new Random();
        private static int MaxScore = int.MaxValue;
        private static string BestRoute;
        public static Schedule s;
        public static int NumberofIterations = 1000000;
        public static double DecreaseTempShift = Math.Pow(alphaShift, NumberofIterations);
        public static double DecreaseTempRemove = Math.Pow(alphaRemove, NumberofIterations);
        public static double DecreaseTempAdd = Math.Pow(alphaAdd, NumberofIterations);
        public static double CapacityPenalty = 18;
        public static double TimePenalty = 0.11;


        public static void Main(string[] args)
        {
            s = new Schedule();
            string[] orderbestand = File.ReadAllLines("Orderbestand.txt");
            string[] afstandenmatrix = File.ReadAllLines("AfstandenMatrix.txt");
            for (int i = 1; i < afstandenmatrix.Length; i++)
            {
                string[] parts = afstandenmatrix[i].Split(";");
                int j = 0;
                int MatrixID1 = int.Parse(parts[j++]);
                int MatrixID2 = int.Parse(parts[j++]);
                int Afstand = int.Parse(parts[j++]);
                int Rijtijd = int.Parse(parts[j++]) * 100;
                afstanden[MatrixID1, MatrixID2] = Afstand;
                tijden[MatrixID1, MatrixID2] = Rijtijd;
            }

            for (int i = 1; i < orderbestand.Length; i++)
            {
                int j = 0;
                string[] parts = orderbestand[i].Split(";");
                int Order = int.Parse(parts[j++]);
                string Plaats = parts[j++].Trim();
                int Frequentie = int.Parse(parts[j++].Remove(1));
                int AantContainers = int.Parse(parts[j++]);
                int VolumePerContainer = int.Parse(parts[j++]);
                int LedigingsDuurMinuten = (int)Math.Round(60 * 100 * double.Parse(parts[j++], NumberStyles.Any, CultureInfo.InvariantCulture));
                int MatrixID = int.Parse(parts[j++]);
                int XCoordinaat = int.Parse(parts[j++]);
                int YCoordinaat = int.Parse(parts[j++]);
                // initialiseer de score superhoog.
                s.Score += LedigingsDuurMinuten * 3 * Frequentie;
                // voeg alleen de orders die een keer per week moeten
                Stop[] Nodes = new Stop[Frequentie];
                Order Neworder = new Order(Nodes);
                for (int k = 0; k < Nodes.Length; k++)
                {
                    Nodes[k] = new Stop(VolumePerContainer * AantContainers, MatrixID, LedigingsDuurMinuten, Order);

                    Nodes[k].PointtoOrder = Neworder;
                }
                s.ToeTeVoegen.Put(Neworder);
            }
            GenereerRoute();//generate all routes
        }

        private static void GenereerRoute()
        {

            //doe random route genereren
            int Iterations = 0;
            long TotalIterations = 0;
            int tempiterations = 0;
            Stopwatch sw = new Stopwatch();
            int elapsed = 0;
            sw.Start();
            double chanceAdd = 0.13;
            double chanceShift = 0.97;
            Operation Add = new Add();
            Operation Remove = new Remove();
            Operation Shift = new Shift();
            string best = "";
            bool dirty = false;
            int IterationsNotimproved = 0;
            int SaveMaxscore = 0;
            double WhenWalkTemp = 2500;
            int WhenWalkIterations = 30000000;
            int CapNot0 = 0;
            int TimeNot0 = 0;
            int PenNot0 = 0;

            while (true)
            {
                if (s.TimePenalty + s.CapacityPenalty == 0 && MaxScore > s.Score)
                {
                    dirty = true;
                    MaxScore = s.Score;
                    best = s.ToString();
                }
                if (sw.Elapsed.TotalSeconds - elapsed > 1)
                {
                    if (dirty)
                    {
                        Console.WriteLine($"ROUTE IMPROVED! New score: {MaxScore / 100d / 60d:N1}");
                        File.WriteAllTextAsync("solution.txt", best);
                        dirty = false;
                    }
                    elapsed = (int)sw.Elapsed.TotalSeconds;
                    Console.WriteLine($"Iterations: {Iterations:N0}, TotalIterations:" +
                        $" {TotalIterations:N0}, CurrentScore: {s.Score / 100d / 60d:N1},\n" +
                        $"MaxScore: {MaxScore / 100d / 60d:N1}, TimePnlty {s.TimePenalty:N1}, CapPnty {s.CapacityPenalty:N1}\n" +
                        $"TimePnty>0: {(double)TimeNot0 / Iterations:P1}, CapPnty > 0: { (double)CapNot0 / Iterations:P1}, Pnlty > 0: {(double)PenNot0 / Iterations:P1}\n" +
                        $"TemperatureShift { TShift:N1}, TemperatureAdd { TAdd:N1}, TemperatureRemove { TRemove:N1}\n" +
                        $"Add:\t\t{Add}\n" +
                        $"Remove:\t\t{Remove}\n" +
                        $"Shift:\t\t{Shift}\n");

                    CapNot0 = 0;
                    TimeNot0 = 0;
                    PenNot0 = 0;
                    Add.Round();
                    Remove.Round();
                    Shift.Round();
                    Iterations = 0;
                }
                Predicate<double> annealShift = DeltaScore => DeltaScore <= 0 || Random.NextDouble() < Math.Exp(-DeltaScore / TShift);
                Predicate<double> annealRemove = DeltaScore => DeltaScore <= 0 || Random.NextDouble() < Math.Exp(-DeltaScore / TRemove);
                Predicate<double> annealAdd = DeltaScore => DeltaScore <= 0 || Random.NextDouble() < Math.Exp(-DeltaScore / TAdd);

                double ChooseOperator = Random.NextDouble();
                if (ChooseOperator <= chanceAdd)
                { //50% chance
                    Add.Run(annealAdd, s);
                }
                else if (ChooseOperator <= chanceShift && ChooseOperator > chanceAdd)
                { //40% chance

                    Shift.Run(annealShift, s);
                }
                else
                {
                    Remove.Run(annealRemove, s);
                }
                if (tempiterations == NumberofIterations) //decrease 
                {
                    if (TRemove > 1000) { TRemove *= DecreaseTempRemove; }
                    else if (TRemove > 300) { TRemove *= DecreaseTempRemove * 1.000001; }
                    if (TAdd > 800) { TAdd *= DecreaseTempAdd; }
                    else if (TAdd > 500) { TAdd *= DecreaseTempAdd * 1.0000001; ; }
                    if (TShift > 700) TShift *= DecreaseTempShift;
                    else if (TShift > 250) { TShift *= DecreaseTempShift * 1.0000001; ; }
                    tempiterations = 0;
                }
                if (chanceShift < 0.99)
                {
                    chanceShift += 0.00000000005;
                }
                if (chanceAdd > 0.05)
                {
                    chanceAdd -= 0.0000000005;
                }

                if (MaxScore > SaveMaxscore)
                {
                    SaveMaxscore = MaxScore;
                    IterationsNotimproved = 0;
                }
                else
                {
                    if (TotalIterations > 500000000 && TShift < WhenWalkTemp) IterationsNotimproved++;
                }
                if (IterationsNotimproved > WhenWalkIterations && TShift < WhenWalkTemp)
                {
                    if (TRemove > TAdd) TAdd = TRemove;
                    TRemove *= 1.1;
                    chanceShift -= 0.01;
                    chanceAdd += 0.05;
                    TAdd *= 1.5;
                    DecreaseTempAdd = Math.Pow(alphaAdd, NumberofIterations);
                    DecreaseTempRemove = Math.Pow(alphaRemove, NumberofIterations);
                    WhenWalkIterations += 5000000;
                    if (TShift > 500) { TShift *= 1.6; }
                    else { TShift *= 1.9; }
                    WhenWalkTemp *= 0.75;
                    IterationsNotimproved = 0;
                    TimePenalty += 0.01;
                    CapacityPenalty *= 2;
                }

                if (s.TimePenalty > 0)
                    TimeNot0++;
                if (s.CapacityPenalty > 0)
                    CapNot0++;
                if (s.TimePenalty > 0 || s.CapacityPenalty > 0)
                    PenNot0++;
                Iterations++;
                TotalIterations++;
                tempiterations++;
            }
        }
    }
}