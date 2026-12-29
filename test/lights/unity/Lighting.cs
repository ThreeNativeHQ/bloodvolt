using UnityEngine;
using UnityEngine.Rendering;
using System.Collections;
public static class Lighting {
    public static IEnumerator Run(Oracle o) {
        var l=new GameObject().AddComponent<Light>();
        var changes=new System.Collections.Generic.List<int>();
        void Changed(ReflectionProbe probe,ReflectionProbe.ReflectionProbeEvent evt){changes.Add((int)evt);}
        ReflectionProbe.reflectionProbeChanged+=Changed;
        var p=new GameObject().AddComponent<ReflectionProbe>();
        p.enabled=false;
        p.enabled=true;
        ReflectionProbe.reflectionProbeChanged-=Changed;
        o.Write("events",changes);
        var s=new GameObject().AddComponent<Skybox>();
        o.Write("FogMode",(int)FogMode.Exponential,(int)FogMode.ExponentialSquared,(int)FogMode.Linear);
        o.Write("LightRenderMode",(int)LightRenderMode.Auto,(int)LightRenderMode.ForcePixel,(int)LightRenderMode.ForceVertex);
        o.Write("LightShadowCasterMode",(int)LightShadowCasterMode.Default,(int)LightShadowCasterMode.DistanceShadowMask,(int)LightShadowCasterMode.ShadowMask);
        o.Write("LightShadows",(int)LightShadows.Hard,(int)LightShadows.None,(int)LightShadows.Soft);
        o.Write("LightType",(int)LightType.Box,(int)LightType.Directional,(int)LightType.Disc,(int)LightType.Point,(int)LightType.Pyramid,(int)LightType.Rectangle,(int)LightType.Spot,(int)LightType.Tube);
        o.Write("ReflectionProbe.ReflectionProbeEvent",(int)ReflectionProbe.ReflectionProbeEvent.ReflectionProbeAdded,(int)ReflectionProbe.ReflectionProbeEvent.ReflectionProbeRemoved);
        o.Write("Rendering.AmbientMode",(int)AmbientMode.Custom,(int)AmbientMode.Flat,(int)AmbientMode.Skybox,(int)AmbientMode.Trilight);
        o.Write("Rendering.DefaultReflectionMode",(int)DefaultReflectionMode.Custom,(int)DefaultReflectionMode.Skybox);
        o.Write("Rendering.LightProbeUsage",(int)LightProbeUsage.BlendProbes,(int)LightProbeUsage.CustomProvided,(int)LightProbeUsage.Off,(int)LightProbeUsage.UseProxyVolume);
        o.Write("Rendering.LightShadowResolution",(int)LightShadowResolution.FromQualitySettings,(int)LightShadowResolution.High,(int)LightShadowResolution.Low,(int)LightShadowResolution.Medium,(int)LightShadowResolution.VeryHigh);
        o.Write("Rendering.ReflectionProbeClearFlags",(int)ReflectionProbeClearFlags.Skybox,(int)ReflectionProbeClearFlags.SolidColor);
        o.Write("Rendering.ReflectionProbeMode",(int)ReflectionProbeMode.Baked,(int)ReflectionProbeMode.Custom,(int)ReflectionProbeMode.Realtime);
        o.Write("Rendering.ReflectionProbeRefreshMode",(int)ReflectionProbeRefreshMode.EveryFrame,(int)ReflectionProbeRefreshMode.OnAwake,(int)ReflectionProbeRefreshMode.ViaScripting);
        o.Write("Rendering.ReflectionProbeTimeSlicingMode",(int)ReflectionProbeTimeSlicingMode.AllFacesAtOnce,(int)ReflectionProbeTimeSlicingMode.IndividualFaces,(int)ReflectionProbeTimeSlicingMode.NoTimeSlicing);
        o.Write("Rendering.ReflectionProbeUsage",(int)ReflectionProbeUsage.BlendProbes,(int)ReflectionProbeUsage.BlendProbesAndSkybox,(int)ReflectionProbeUsage.Off,(int)ReflectionProbeUsage.Simple);
        o.Write("Rendering.ShadowCastingMode",(int)ShadowCastingMode.Off,(int)ShadowCastingMode.On,(int)ShadowCastingMode.ShadowsOnly,(int)ShadowCastingMode.TwoSided);
        o.Write("ShadowmaskMode",(int)ShadowmaskMode.DistanceShadowmask,(int)ShadowmaskMode.Shadowmask);
        o.Write("ShadowObjectsFilter",(int)ShadowObjectsFilter.AllObjects,(int)ShadowObjectsFilter.DynamicOnly,(int)ShadowObjectsFilter.StaticOnly);
        o.Write("ShadowProjection",(int)ShadowProjection.CloseFit,(int)ShadowProjection.StableFit);
        o.Write("ShadowQuality",(int)ShadowQuality.All,(int)ShadowQuality.Disable,(int)ShadowQuality.HardOnly);
        o.Write("ShadowResolution",(int)ShadowResolution.High,(int)ShadowResolution.Low,(int)ShadowResolution.Medium,(int)ShadowResolution.VeryHigh);
        o.Write("Light.areaSize",l.areaSize);
        o.Write("Light.bounceIntensity",l.bounceIntensity);
        o.Write("Light.boundingSphereOverride",l.boundingSphereOverride);
        o.Write("Light.color",l.color);
        o.Write("Light.colorTemperature",l.colorTemperature);
        o.Write("Light.commandBufferCount",l.commandBufferCount);
        o.Write("Light.cookieSize2D",l.cookieSize2D);
        o.Write("Light.cullingMask",l.cullingMask);
        o.Write("Light.dilatedRange",l.dilatedRange);
        o.Write("Light.enableSpotReflector",l.enableSpotReflector);
        o.Write("Light.flare",l.flare != null);
        o.Write("Light.forceVisible",l.forceVisible);
        o.Write("Light.innerSpotAngle",l.innerSpotAngle);
        o.Write("Light.intensity",l.intensity);
        o.Write("Light.lightShadowCasterMode",(int)l.lightShadowCasterMode);
        o.Write("Light.luxAtDistance",l.luxAtDistance);
        o.Write("Light.range",l.range);
        o.Write("Light.renderMode",(int)l.renderMode);
        o.Write("Light.renderingLayerMask",l.renderingLayerMask);
        o.Write("Light.shadowAngle",l.shadowAngle);
        o.Write("Light.shadowBias",l.shadowBias);
        o.Write("Light.shadowCustomResolution",l.shadowCustomResolution);
        o.Write("Light.shadowMatrixOverride",l.shadowMatrixOverride);
        o.Write("Light.shadowNearPlane",l.shadowNearPlane);
        o.Write("Light.shadowNormalBias",l.shadowNormalBias);
        o.Write("Light.shadowResolution",(int)l.shadowResolution);
        o.Write("Light.shadowStrength",l.shadowStrength);
        o.Write("Light.shadows",(int)l.shadows);
        o.Write("Light.shapeRadius",l.shapeRadius);
        o.Write("Light.spotAngle",l.spotAngle);
        o.Write("Light.type",(int)l.type);
        o.Write("Light.useBoundingSphereOverride",l.useBoundingSphereOverride);
        o.Write("Light.useColorTemperature",l.useColorTemperature);
        o.Write("Light.useShadowMatrixOverride",l.useShadowMatrixOverride);
        o.Write("Light.useViewFrustumForShadowCasterCull",l.useViewFrustumForShadowCasterCull);
        o.Write("ReflectionProbe.backgroundColor",p.backgroundColor);
        o.Write("ReflectionProbe.blendDistance",p.blendDistance);
        o.Write("ReflectionProbe.bounds",p.bounds);
        o.Write("ReflectionProbe.boxProjection",p.boxProjection);
        o.Write("ReflectionProbe.center",p.center);
        o.Write("ReflectionProbe.clearFlags",(int)p.clearFlags);
        o.Write("ReflectionProbe.cullingMask",p.cullingMask);
        o.Write("ReflectionProbe.defaultTextureHDRDecodeValues",ReflectionProbe.defaultTextureHDRDecodeValues);
        o.Write("ReflectionProbe.exposureValue",p.exposureValue);
        o.Write("ReflectionProbe.farClipPlane",p.farClipPlane);
        o.Write("ReflectionProbe.hdr",p.hdr);
        o.Write("ReflectionProbe.importance",p.importance);
        o.Write("ReflectionProbe.intensity",p.intensity);
        o.Write("ReflectionProbe.maxBakedCubemapResolution",ReflectionProbe.maxBakedCubemapResolution);
        o.Write("ReflectionProbe.minBakedCubemapResolution",ReflectionProbe.minBakedCubemapResolution);
        o.Write("ReflectionProbe.mode",(int)p.mode);
        o.Write("ReflectionProbe.nearClipPlane",p.nearClipPlane);
        o.Write("ReflectionProbe.refreshMode",(int)p.refreshMode);
        o.Write("ReflectionProbe.renderDynamicObjects",p.renderDynamicObjects);
        o.Write("ReflectionProbe.resolution",p.resolution);
        o.Write("ReflectionProbe.shadowDistance",p.shadowDistance);
        o.Write("ReflectionProbe.size",p.size);
        o.Write("ReflectionProbe.textureHDRDecodeValues",p.textureHDRDecodeValues);
        o.Write("ReflectionProbe.timeSlicingMode",(int)p.timeSlicingMode);
        o.Write("RenderSettings.ambientEquatorColor",RenderSettings.ambientEquatorColor);
        o.Write("RenderSettings.ambientGroundColor",RenderSettings.ambientGroundColor);
        o.Write("RenderSettings.ambientIntensity",RenderSettings.ambientIntensity);
        o.Write("RenderSettings.ambientLight",RenderSettings.ambientLight);
        o.Write("RenderSettings.ambientMode",(int)RenderSettings.ambientMode);
        o.Write("RenderSettings.ambientSkyColor",RenderSettings.ambientSkyColor);
        o.Write("RenderSettings.defaultReflectionMode",(int)RenderSettings.defaultReflectionMode);
        o.Write("RenderSettings.defaultReflectionResolution",RenderSettings.defaultReflectionResolution);
        o.Write("RenderSettings.flareFadeSpeed",RenderSettings.flareFadeSpeed);
        o.Write("RenderSettings.flareStrength",RenderSettings.flareStrength);
        o.Write("RenderSettings.fog",RenderSettings.fog);
        o.Write("RenderSettings.fogColor",RenderSettings.fogColor);
        o.Write("RenderSettings.fogDensity",RenderSettings.fogDensity);
        o.Write("RenderSettings.fogEndDistance",RenderSettings.fogEndDistance);
        o.Write("RenderSettings.fogMode",(int)RenderSettings.fogMode);
        o.Write("RenderSettings.fogStartDistance",RenderSettings.fogStartDistance);
        o.Write("RenderSettings.haloStrength",RenderSettings.haloStrength);
        o.Write("RenderSettings.reflectionBounces",RenderSettings.reflectionBounces);
        o.Write("RenderSettings.reflectionIntensity",RenderSettings.reflectionIntensity);
        o.Write("RenderSettings.skybox",RenderSettings.skybox != null);
        o.Write("RenderSettings.subtractiveShadowColor",RenderSettings.subtractiveShadowColor);
        o.Write("RenderSettings.sun",RenderSettings.sun != null);
        o.Write("Skybox.material",s.material != null);
        o.Write("construct",new Light()==null,new ReflectionProbe()==null,new Skybox()==null,new Flare()==null);
        o.Write("textures",l.cookie==null,p.customBakedTexture==null,p.bakedTexture==null,p.texture==null,p.realtimeTexture==null,RenderSettings.customReflectionTexture==null);
        o.Write("units",(int)l.lightUnit,(int)l.lightmapBakeType,(int)LightmapBakeType.Baked,(int)LightmapBakeType.Mixed,(int)LightmapBakeType.Realtime,
            (int)LightUnit.Candela,(int)LightUnit.Ev100,(int)LightUnit.Lumen,(int)LightUnit.Lux,(int)LightUnit.Nits);
        var output=l.bakingOutput;
        o.Write("baking",output.isBaked,(int)output.lightmapBakeType,(int)output.mixedLightingMode,output.occlusionMaskChannel,output.probeOcclusionLightIndex);
        var layers=new float[32];
        layers[3]=42;
        l.layerShadowCullDistances=layers;
        l.SetLightDirty();
        o.Write("layers",l.layerShadowCullDistances.Length,l.layerShadowCullDistances[3],l.range);
        l.intensity=4;
        l.Reset();
        p.intensity=3;
        p.Reset();
        o.Write("reset",l.intensity,p.intensity);
        p.mode=ReflectionProbeMode.Realtime;
        p.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
        p.timeSlicingMode=ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        p.resolution=16;
        ReflectionProbe.UpdateCachedState();
        int job=p.RenderProbe();
        yield return null;
        yield return null;
        o.Write("capture",job>=0,p.IsFinishedRendering(job),p.texture!=null);
        p.enabled=false;
        var c=new GameObject().AddComponent<Camera>();
        c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=new Color32(49,77,121,255);
        c.allowHDR=true;
        c.allowMSAA=false;
        c.fieldOfView=10;
        c.targetTexture=new RenderTexture(9,9,24,RenderTextureFormat.ARGBFloat,RenderTextureReadWrite.Linear);
        var sample=new Texture2D(1,1,TextureFormat.RGBAFloat,false,true);
        float Read() {
            c.Render();
            RenderTexture.active=c.targetTexture;
            sample.ReadPixels(new Rect(4,4,1,1),0,0);
            sample.Apply();
            return sample.GetPixel(0,0).r;
        }
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=Color.black;
        RenderSettings.reflectionIntensity=0;
        var q=GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.transform.position=Vector3.forward*6;
        var m=new Material(Shader.Find("Standard"));
        q.GetComponent<MeshRenderer>().sharedMaterial=m;
        m.SetFloat("_Glossiness",0);
        l.type=LightType.Directional;
        o.Write("direct",Read());
        l.range=5;
        l.spotAngle=60;
        foreach(var type in new[]{LightType.Point,LightType.Spot}) {
            l.type=type;
            var row=new float[51];
            for(int i=0;i<=50;i++){
                l.transform.position=Vector3.forward*(6-(type==LightType.Point ? Mathf.Max(.01f,i*.1f):1));
                l.transform.rotation=Quaternion.Euler(0,type==LightType.Point?0:i*.65f,0);
                row[i]=Read();
            }
            o.Write(type.ToString(),row);
        }
        l.enabled=false;
        var cube=new Cubemap(16,TextureFormat.RGBAHalf,true);
        for(int face=0;face<6;face++)
        for(int y=0;y<16;y++)
        for(int x=0;x<16;x++)cube.SetPixel((CubemapFace)face,x,y,Color.white);
        cube.Apply();
        RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;
        var changed=0;
        void Sky(Texture t){changed++;}
        ReflectionProbe.defaultReflectionTexture+=Sky;
        RenderSettings.customReflectionTexture=cube;
        ReflectionProbe.UpdateCachedState();
        o.Write("defaultCube",changed,ReflectionProbe.defaultTexture==cube,ReflectionProbe.defaultTexture!=null);
        ReflectionProbe.defaultReflectionTexture-=Sky;
        foreach(int angle in new[]{0,30,60}) {
            c.transform.rotation=Quaternion.Euler(0,angle,0);
            c.transform.position=q.transform.position-c.transform.forward*2;
            foreach(string term in new[]{"ambient","reflection"}) {
                RenderSettings.ambientLight=term=="ambient"?Color.gray:Color.black;
                RenderSettings.reflectionIntensity=term=="ambient"?0:1;
                var row=new float[25];
                for(int i=0;i<25;i++){
                    m.SetFloat("_Metallic",i%5*.25f);
                    m.SetFloat("_Glossiness",i/5*.25f);
                    row[i]=Read();
                }
                o.Write(term+angle,row);
            }
        }
        RenderTexture.active=null;
        c.targetTexture.Release();
        foreach(var x in new[]{q,c.gameObject,p.gameObject,l.gameObject,s.gameObject})Object.Destroy(x);
        yield return null;
        yield break;
    }
}
