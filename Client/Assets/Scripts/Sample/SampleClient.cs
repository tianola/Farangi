using System;
using StorybookFarm.Client.World;
using StorybookFarm.Protocol;
using StorybookFarm.Protocol.Sample;
using UnityEngine;

namespace StorybookFarm.Client.Sample
{
    // The client half of the sample. It exists only after a server that runs the sample said so,
    // which keeps the two sides from disagreeing.
    public sealed class SampleClient
    {
        public ISolidWorld Solid { get; } = new BoxWorld();
        public ICameraRig Camera { get; }
        public IInputMap Input { get; }
        public IDriver Driver { get; } = new StraightDriver();
        public IHands Hands { get; }
        private readonly ICityView city;
        private readonly IHud hud;
        private readonly ILook look = new PlainLook();
        private readonly ISounds sounds = new NoSounds();
        private readonly IPlacesView places = new NoPlaces();

        public SampleClient(Transform root, Func<Vector2> touchStick)
        {
            WorldGen.Sample = true;
            Ground.Load();
            Camera = new PlayerCamera();
            Input = new InputMap(touchStick);
            Hands = new GreyHands();
            city = new GreyCity(root);
            hud = new TextHud(root, () => Camera.Next(Driver.Driving));
        }

        public static bool AskedFor => Array.IndexOf(Environment.GetCommandLineArgs(), "-cameraMode") >= 0;

        // Everything drawn from the newest snapshot. The camera moves afterwards, in FarmGame.
        public void Show(FarmSnapshot farm, PlayerSnapshot local, float dt)
        {
            var car = Pickup(farm);
            Driver.Tick(Input, car, car != null && local != null && car.driverId == local.id, dt);
            if (farm == null) return;
            city.Show(farm, dt);
            hud.Show(farm, local, Input, Driver.Driving);
            look.Tick(farm, dt);
            sounds.Tick(farm, dt);
            places.Show(farm, dt);
        }

        public static VehicleSnapshot Pickup(FarmSnapshot farm)
        {
            if (farm?.vehicles != null)
                foreach (var car in farm.vehicles)
                    if (car.id == SampleVehicles.Pickup) return car;
            return null;
        }
    }
}
