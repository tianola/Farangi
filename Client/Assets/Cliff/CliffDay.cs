using System;
using System.Collections.Generic;

namespace StorybookFarm.Cliff
{
    public enum Buyer { Top, Middle, Deep, Bottom }
    public enum ParcelState { None, Carried, Delivered }
    public enum Evening { NotYet, Ringing, Offered, Rush, Box, Done }
    public enum Upgrade { None, Beds, Tyres, Net }
    public enum BedState { Ripe, Empty, Planted, Tagged }

    public sealed class Parcel
    {
        public int Pay; public float Limit; public ParcelState State; public float Taken; public int Knocks;
    }

    // The rules of one day, without Unity, so that the money can be tested.
    public sealed class CliffDay
    {
        public const float WakeHour = 8f, DueHour = 22f, EndHour = 24f, EveningHour = 17f;
        public const float SecondsPerHour = 50f, LongestHold = 240f;
        public const int TruckRoom = 8, FirstBeds = 6, MostBeds = 8;
        public const int RushPay = 45, RushBonus = 15, BoxPay = 130, Fine = 40;
        public const float RushLimit = 100f;

        private static readonly int[] Price = { 9, 14, 22, 34 }, Wants = { 99, 3, 3, 4 };

        public int Number { get; private set; } = 1;
        public float Hour { get; private set; } = WakeHour;
        public float Seconds { get; private set; }
        public int Cash { get; private set; } = 10;
        public int Due { get; private set; } = 240;
        public int Paid { get; private set; }
        public bool LetterRead { get; private set; }
        public bool DeadlinePassed { get; private set; }
        public int TruckCrates { get; private set; }
        public bool HandCrate { get; private set; }
        public Upgrade Chosen { get; private set; }
        public bool GiftTaken { get; private set; }
        public bool Tyres { get; private set; }
        public bool Net { get; private set; }
        public Evening Evening { get; private set; }
        public float EveningStart { get; private set; }
        public int EveningKnocks { get; private set; }
        public int EarnedToday { get; private set; }
        public int SoldToday { get; private set; }
        public readonly List<BedState> Beds = new List<BedState>();
        public readonly Parcel[] Parcels = new Parcel[3];
        private readonly int[] sold = new int[4];
        private float held;

        public int Left => Math.Max(0, Due - Paid);
        public bool AllPaid => Left == 0;
        public bool BottomOpen => Number >= 2;
        public bool ParcelsTaken => Parcels[0].State != ParcelState.None;
        public bool ParcelsDone => Array.TrueForAll(Parcels, p => p.State == ParcelState.Delivered);
        public bool Loaded => TruckCrates > 0 || HandCrate;
        public static int PriceOf(Buyer buyer) => Price[(int)buyer];
        public int StillWants(Buyer buyer) => Math.Max(0, Wants[(int)buyer] - sold[(int)buyer]);

        public CliffDay()
        {
            for (var i = 0; i < FirstBeds; i++) Beds.Add(BedState.Ripe);
            NewParcels();
        }

        private void NewParcels()
        {
            Parcels[0] = new Parcel { Pay = 20, Limit = 60f };
            Parcels[1] = new Parcel { Pay = 24, Limit = 85f };
            Parcels[2] = new Parcel { Pay = 32, Limit = 120f };
        }

        public void ReadLetter() => LetterRead = true;

        // The clock waits for the letter, for a chase, and for a slow first round of work.
        public void Tick(float seconds, bool chased)
        {
            Seconds += seconds;
            if (!LetterRead || chased) return;
            var next = Hour + seconds / SecondsPerHour;
            var working = Evening == Evening.NotYet && !(ParcelsDone && !Loaded && SoldToday > 0);
            if (working && next > EveningHour && held < LongestHold) { held += seconds; Hour = EveningHour; return; }
            Hour = Math.Min(EndHour, next);
            if (Evening == Evening.NotYet && (!working || Hour >= EveningHour))
            {
                Hour = Math.Max(Hour, EveningHour);
                Evening = Evening.Ringing;
            }
            if (Hour >= DueHour && !DeadlinePassed) DeadlinePassed = true;
        }

        public bool Harvest(int bed)
        {
            if (HandCrate || Beds[bed] != BedState.Ripe) return false;
            Beds[bed] = BedState.Empty; HandCrate = true; return true;
        }

        public bool Plant(int bed)
        {
            if (HandCrate || Beds[bed] != BedState.Empty) return false;
            Beds[bed] = BedState.Planted; return true;
        }

        public bool Load()
        {
            if (!HandCrate || TruckCrates >= TruckRoom) return false;
            HandCrate = false; TruckCrates++; return true;
        }

        public bool Unload()
        {
            if (HandCrate || TruckCrates == 0) return false;
            HandCrate = true; TruckCrates--; return true;
        }

        public int Sell(Buyer buyer, bool truckNear)
        {
            var have = (HandCrate ? 1 : 0) + (truckNear ? TruckCrates : 0);
            var count = Math.Min(have, StillWants(buyer));
            if (count == 0) return 0;
            sold[(int)buyer] += count; SoldToday += count;
            var rest = count;
            if (HandCrate) { HandCrate = false; rest--; }
            TruckCrates -= rest;
            return Earn(count * PriceOf(buyer));
        }

        public bool TakeParcels()
        {
            if (ParcelsTaken || Evening != Evening.NotYet) return false;
            foreach (var parcel in Parcels) { parcel.State = ParcelState.Carried; parcel.Taken = Seconds; }
            return true;
        }

        public float ParcelTime(int index) => Parcels[index].Limit - (Seconds - Parcels[index].Taken);

        public int Deliver(int index)
        {
            var parcel = Parcels[index];
            if (parcel.State != ParcelState.Carried) return 0;
            var pay = parcel.Knocks >= 3 ? parcel.Pay / 2 : parcel.Pay;
            if (ParcelTime(index) >= 0f && parcel.Knocks < 3) pay += parcel.Pay / 4;
            parcel.State = ParcelState.Delivered;
            return Earn(pay);
        }

        public void Knock()
        {
            if (Net) return;
            foreach (var parcel in Parcels) if (parcel.State == ParcelState.Carried) parcel.Knocks++;
            if (Evening == Evening.Rush) EveningKnocks++;
        }

        public void AnswerPhone() { if (Evening == Evening.Ringing) Evening = Evening.Offered; }

        public bool TakeRush()
        {
            if (Evening != Evening.Offered) return false;
            Evening = Evening.Rush; EveningStart = Seconds; EveningKnocks = 0; return true;
        }

        public bool TakeBox()
        {
            if (Evening != Evening.Offered) return false;
            Evening = Evening.Box; EveningStart = Seconds; return true;
        }

        public float RushTime => RushLimit - (Seconds - EveningStart);

        public int DeliverRush()
        {
            if (Evening != Evening.Rush) return 0;
            Evening = Evening.Done;
            return Earn(RushPay + (RushTime >= 0f && EveningKnocks < 3 ? RushBonus : 0));
        }

        public int DeliverBox()
        {
            if (Evening != Evening.Box) return 0;
            Evening = Evening.Done;
            return Earn(BoxPay);
        }

        // Caught: the box is gone and the fine comes out of the pocket, never below zero.
        public int Arrest()
        {
            if (Evening == Evening.Box) Evening = Evening.Done;
            return Lose(Fine);
        }

        public int Lose(int amount) { var lost = Math.Min(Cash, amount); Cash -= lost; return lost; }

        private int Earn(int amount) { Cash += amount; EarnedToday += amount; return amount; }

        public int Pay()
        {
            if (DeadlinePassed) return 0;
            var amount = Math.Min(Cash, Left);
            Cash -= amount; Paid += amount;
            return amount;
        }

        public bool TakeGift(Upgrade upgrade)
        {
            if (!AllPaid || GiftTaken || upgrade == Upgrade.None) return false;
            if (upgrade == Upgrade.Beds && Beds.Count >= MostBeds || upgrade == Upgrade.Tyres && Tyres || upgrade == Upgrade.Net && Net) return false;
            GiftTaken = true; Chosen = upgrade;
            if (upgrade == Upgrade.Beds) while (Beds.Count < MostBeds) Beds.Add(BedState.Ripe);
            Tyres |= upgrade == Upgrade.Tyres; Net |= upgrade == Upgrade.Net;
            return true;
        }

        // Half paid buys time for the rest; less than half costs two beds until the debt is settled.
        public (int carried, bool tagged) Sleep()
        {
            var carried = 0; var tagged = false;
            if (!AllPaid) { carried = (int)Math.Ceiling(Left * 1.1); tagged = Paid * 2 < Due; }
            for (var i = 0; i < Beds.Count; i++)
                if (Beds[i] == BedState.Planted || Beds[i] == BedState.Tagged) Beds[i] = BedState.Ripe;
            if (tagged) for (var i = 0; i < 2; i++) Beds[i] = BedState.Tagged;
            Number++; Hour = WakeHour; held = 0f; Paid = 0; Due = 240 + 60 * (Number - 1) + carried;
            Evening = Evening.NotYet; DeadlinePassed = GiftTaken = LetterRead = false; Chosen = Upgrade.None;
            EarnedToday = SoldToday = EveningKnocks = 0; HandCrate = false;
            Array.Clear(sold, 0, sold.Length); NewParcels();
            return (carried, tagged);
        }
    }
}
