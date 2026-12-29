using UnityEngine;
using System.Collections;
public static class Lens {
    public static IEnumerator Run(Oracle o) {
        var c=new GameObject().AddComponent<Camera>();
        o.Write("limits",Camera.kMinAperture,Camera.kMaxAperture,Camera.kMinBladeCount,Camera.kMaxBladeCount);
        o.Write("settings",(int)c.cameraType,(int)c.depthTextureMode,(int)c.opaqueSortMode,c.layerCullSpherical,c.renderCloudsInSceneView,(int)c.renderingPath,(int)c.actualRenderingPath,(int)c.sceneViewFilterMode,c.clearStencilAfterLightingPass,c.useJitteredProjectionMatrixForTransparentRendering,c.commandBufferCount,c.activeTexture==null,Camera.current==null,c.velocity);
        o.Write("stereo",(int)c.stereoActiveEye,c.stereoEnabled,c.stereoSeparation,c.stereoConvergence,(int)c.stereoTargetEye,c.areVRStereoViewMatricesWithinSingleCullTolerance);
        c.transparencySortMode=TransparencySortMode.CustomAxis;
        c.transparencySortAxis=Vector3.right;
        c.ResetTransparencySortSettings();
        o.Write("transparency",(int)c.transparencySortMode,c.transparencySortAxis);
        var distances=c.layerCullDistances;
        distances[7]=34;
        c.layerCullDistances=distances;
        distances[7]=55;
        o.Write("distances",c.layerCullDistances.Length,c.layerCullDistances[7]);
        c.aspect=2;
        c.usePhysicalProperties=true;
        c.sensorSize=new Vector2(36,24);
        c.focalLength=40;
        c.lensShift=new Vector2(.2f,-.1f);
        foreach(var mode in new[]{Camera.GateFitMode.None,Camera.GateFitMode.Vertical,Camera.GateFitMode.Horizontal,Camera.GateFitMode.Fill,Camera.GateFitMode.Overscan}){
            c.gateFit=mode;
            var gate=new Camera.GateFitParameters(mode,c.aspect);
            Camera.CalculateProjectionMatrixFromPhysicalProperties(out var p,40,c.sensorSize,c.lensShift,.3f,1000,gate);
            o.Write("gate"+mode,(int)gate.mode,gate.aspect,c.fieldOfView,c.GetGateFittedFieldOfView(),c.GetGateFittedLensShift(),p.m00,p.m11,p.m02,p.m12,p.m22,p.m23,c.projectionMatrix.m00,c.projectionMatrix.m11,c.projectionMatrix.m02,c.projectionMatrix.m12);
        }
        c.Reset();
        o.Write("reset",c.usePhysicalProperties,c.fieldOfView,c.layerCullDistances[7]);
        var all=new Camera[Camera.allCamerasCount];
        o.Write("all",Camera.GetAllCameras(all)==Camera.allCameras.Length,System.Array.IndexOf(all,c)>=0);
        c.targetTexture=new RenderTexture(64,32,16);
        c.pixelRect=new Rect(1,2,20,12);
        o.Write("pixels",c.pixelRect.x,c.pixelRect.y,c.pixelRect.width,c.pixelRect.height,c.targetTexture.width);
        c.targetTexture.Release();
        yield break;
    }
}
