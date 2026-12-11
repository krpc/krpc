using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.Service.StdLib;
using KRPC.SpaceCenter;
using KRPC.SpaceCenter.Services.Parts;
using KRPC.Utils;
using UnityEngine;

namespace KRPC.DockingCamera
{
    /// <summary>
    /// The part modules of a Docking Camera (KURS) camera.
    /// </summary>
    public sealed class CameraModules : ModuleNames
    {
        /// <summary>
        /// Create the list of names.
        /// </summary>
        public CameraModules() : base(API.ModuleNames)
        {
        }
    }

    /// <summary>
    /// A camera from Docking Camera (KURS), on an onboard camera part or a docking port.
    /// </summary>
    [KRPCClass(Service = "DockingCamera")]
    public class Camera : NamedModule<CameraModules>
    {
        const int imageSize = 256;

        internal static bool Is(SpaceCenter.Services.Parts.Part part)
        {
            return API.GetModule(part.InternalPart) != null;
        }

        internal Camera(SpaceCenter.Services.Parts.Part part)
            : this(part, Reference(part))
        {
        }

        internal Camera(SpaceCenter.Services.Parts.Part part, ModuleRef reference)
            : base(part, reference)
        {
        }

        static ModuleRef Reference(SpaceCenter.Services.Parts.Part part)
        {
            var module = API.GetModule(part.InternalPart);
            if (module == null)
                throw new ArgumentException("Part is not a Camera");
            return ModuleRef.ForModule(module);
        }

        /// <summary>
        /// The image from the camera, 256 by 256 pixels.
        /// Throws an exception if the camera is off or not started.
        /// </summary>
        /// <param name="format">The format of the image.</param>
        /// <param name="quality">The quality of a JPEG image, from 1 to 100.</param>
        /// <returns>The image data.</returns>
        /// <remarks>
        /// The camera is switched on by setting the <c>IsEnabled</c> field of its
        /// <c>PartCameraModule</c> or <c>DockingCameraModule</c> to <c>true</c>, which also opens
        /// the camera window.
        /// </remarks>
        [KRPCMethod(GameScene = GameScene.Flight)]
        public byte[] Image(ImageFormat format = ImageFormat.PNG, int quality = 75)
        {
            ImageEncoder.CheckQuality(format, quality);
            return API.GetImage(InternalModule, imageSize, imageSize, format, quality);
        }
    }
}
