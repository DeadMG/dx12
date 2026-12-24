using System;
using System.Collections.Generic;
using Data.Space;
using Simulation;
using System.Numerics;
using System.Linq;

namespace UI
{
    public class Scenario
    {
        private ScreenSize screenSize;
        private Volume currentVolume;

        public Scenario(ScreenSize screenSize, Volume currentVolume)
        {
            this.screenSize = screenSize;
            this.currentVolume = currentVolume;
        }

        // Units and volumes are replaced whenever they change, so these refer to them by Id.
        public Guid? Hover { get; set; }
        public HashSet<Guid> Highlight { get; } = new HashSet<Guid>();
        public HashSet<Guid> Selection { get; } = new HashSet<Guid>();
        public Dictionary<Guid, Camera> Cameras { get; } = new Dictionary<Guid, Camera>();
        public ScreenRectangle? SelectionBox { get; set; }

        public Camera CameraFor(Guid volumeId)
        {
            if (!Cameras.ContainsKey(volumeId)) Cameras[volumeId] = new Camera(new CameraData(screenSize, new Vector3(0, 30, 0), Quaternion.CreateFromAxisAngle(new Vector3(1, 0, 0), 90f.ToRadians()), 45f));
            return Cameras[volumeId];
        }

        /// <summary>
        /// The state of the volume being shown. Rendering reads this, so only change it between frames.
        /// </summary>
        public Volume CurrentVolume
        {
            get => currentVolume;
            set => currentVolume = value;
        }

        public ScreenSize ScreenSize
        {
            get => screenSize;
            set
            {
                screenSize = value;

                var volumeIds = Cameras.Keys.ToArray();
                foreach (var volumeId in volumeIds)
                {
                    var existing = Cameras[volumeId];
                    Cameras[volumeId] = new Camera(existing.Data with { ScreenSize = value });
                }
            }
        }

        public Camera CurrentCamera
        {
            get { return CameraFor(currentVolume.Id); }
            set { Cameras[currentVolume.Id] = value; }
        }
    }
}
