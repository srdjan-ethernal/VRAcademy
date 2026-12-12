using System;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Scripting;
using VRAcademy.Environment;
using Stage = VRAcademy.Heights.HeightsAttempt.Stage;

namespace VRAcademy.Heights
{
    [Preserve]
    public sealed class HeightsTraining : MonoBehaviour
    {
        [Serializable] sealed class View
        {
            public string phase, tag;
            public int step, number, question, misses, attempts, correct, incorrectChoice;
            public int[] order, paper, given;
        }
        public NorthWorksFacility Facility;
        readonly HeightsAttempt lesson = new HeightsAttempt();
        Camera cam;
        Transform gate;
        Quaternion gateClosed;
        Vector3 east, north, origin, eyeGoal, focusGoal, focus;
        Vector3[] targets;
        GameObject barrier, lockTag, tool, toolCase, radio, cordonPost, workOrder, assetPlate, acknowledgement;
        int wrong = -1;
        float zoom = 1, orbit;
        Material ink, amber, teal, cream, metal, red;
        static readonly Vector3 Up = Vector3.up;
        static readonly float[] Width = {4.5f,5.2f,2.0f,2.9f,2.2f,2.4f};
        [DllImport("__Internal")] static extern void HeightsPublish(string json);
        [DllImport("__Internal")] static extern void HeightsPin(float x,float y,int visible);
        [DllImport("__Internal")] static extern int FieldStationIndex();
        int fieldZone;
        GameObject[] recordMarkers;
        Vector3 P(float x,float y,float z) => origin+east*x+north*y+Up*z;
        Transform Named(string name) => Facility.GetComponentsInChildren<Transform>(true).First(t=>t.name==name);
        Material Paint(string name, string hex, float metallic=0)
        {
            var m=new Material(Facility.GetComponentInChildren<MeshRenderer>().sharedMaterial.shader);
            ColorUtility.TryParseHtmlString("#"+hex,out var c);
            m.color=c; m.name=name; m.SetFloat("_Metallic",metallic); m.SetFloat("_Glossiness",.35f);
            return m;
        }
        GameObject Part(string name,Vector3 pos,Vector3 size,Material mat,PrimitiveType type=PrimitiveType.Cube)
        {
            var g=GameObject.CreatePrimitive(type);
            g.name=name; g.transform.SetParent(transform,true); g.transform.position=pos;
            g.transform.rotation=Quaternion.LookRotation(north,Up); g.transform.localScale=size;
            g.GetComponent<Renderer>().sharedMaterial=mat;
            Destroy(g.GetComponent<Collider>());
            return g;
        }
        void Start()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput=false;
#endif
            cam=Camera.main;
            var z=Facility.Stations;
            origin=z[0].Zone.position;
            east=Vector3.ProjectOnPlane(z[3].Zone.position-z[1].Zone.position,Up).normalized;
            north=Vector3.ProjectOnPlane(Vector3.ProjectOnPlane(z[0].Zone.position-z[1].Zone.position,Up),east).normalized;
#if UNITY_WEBGL && !UNITY_EDITOR
            fieldZone=FieldStationIndex();
#endif
            if(fieldZone>0) PrepareFieldStation();
            else PrepareHeights();
            ResetProps();
            cam.orthographic=true; cam.allowHDR=false;
            QualitySettings.shadows=ShadowQuality.All;
            Application.targetFrameRate=30;
            SetShot(true);
            Publish();
        }
        void PrepareFieldStation()
        {
            string[][] landmarks={
                new[]{"Hook_OperatorSeat","Hook_Forks","FreightPallet","PedestrianBarrier","PalletRacking","Forklift"},
                new[]{"AttendantStation","Hook_Manway","Hook_PortableGasMonitor","Hook_Ventilator","Hook_RetrievalWinch","AttendantStation"},
                new[]{"Hook_GasDetector","AlarmPanel","AccessProtection","MusterPoint","MusterPoint","AccessProtection"}
            };
            float[][] offsets={ new[]{0f,.1f,.6f,.8f,1.6f,.95f}, new[]{1.45f,0f,0f,0f,0f,.93f}, new[]{0f,1.55f,.8f,1.85f,1.2f,.50f} };
            origin=Facility.Stations[fieldZone].Zone.position;
            var names=landmarks[fieldZone-1];
            targets=names.Select((n,i)=>Named(n).position+Up*offsets[fieldZone-1][i]).ToArray();
            var recorded=Paint("Inspection record","126B61");
            recordMarkers=targets.Select((p,i)=>Part("Station record "+(i+1),p+Up*.22f-east*.18f,
                new Vector3(.24f,.17f,.025f),recorded)).ToArray();
        }
        void PrepareHeights()
        {
            gate=Named("SwingGate"); gateClosed=gate.rotation;
            ink=Paint("Graphite","24383C"); amber=Paint("Warning enamel","F2BD41");
            cream=Paint("Paper","EFECD7"); metal=Paint("Tool steel","ACBAB9",.68f);
            teal=Paint("Radio body","236F67"); red=Paint("Hold tag","CD4B3D");
            workOrder=Part("Work-order board",P(2.78f,-2.32f,1.24f),new Vector3(.80f,.68f,.065f),ink);
            Part("Board pedestal",P(2.78f,-2.32f,.51f),new Vector3(.095f,.095f,1.04f),metal);
            Part("Work sheet",workOrder.transform.position-north*.045f,new Vector3(.49f,.48f,.018f),cream);
            for(int i=0;i<4;i++) Part("Work order line",workOrder.transform.position-north*.06f+Up*(.14f-i*.075f),new Vector3(.32f,.014f,.008f),ink);
            Vector3 a=P(-1.75f,-2.08f,0), b=P(1.10f,-2.08f,0);
            foreach(var p in new[]{a,b}) {
                Part("Barrier foot",p+Up*.05f,new Vector3(.34f,.05f,.34f),ink,PrimitiveType.Cylinder);
                Part("Barrier stanchion",p+Up*.53f,new Vector3(.09f,.5f,.09f),amber,PrimitiveType.Cylinder);
            }
            barrier=Part("Deployed exclusion belt",(a+b)*.5f+Up*.89f,new Vector3(2.85f,.13f,.025f),amber);
            cordonPost=Part("Belt socket",b+Up*.92f,new Vector3(.17f,.12f,.17f),ink);
            var rack=Named("HarnessInspectionRack").position;
            lockTag=Part("Quarantine tag",rack-north*.24f+Up*1.22f+east*.16f,new Vector3(.20f,.30f,.025f),red);
            var damaged=Part("Damaged training sample",rack-north*.21f+Up*.78f+east*.19f,new Vector3(.06f,.26f,.04f),amber);
            for(int i=0;i<4;i++) Part("Loose webbing fibre",damaged.transform.position+east*(.018f*i-.03f)-Up*(.13f+.012f*i),new Vector3(.007f,.11f,.017f),cream);
            toolCase=Part("Lidded tool carrier",P(.81f,-.68f,3.32f),new Vector3(.61f,.32f,.38f),teal);
            Part("Carrier lid",toolCase.transform.position+Up*.18f,new Vector3(.64f,.055f,.40f),ink);
            tool=Part("Loose inspection wrench",P(.15f,-1.27f,3.18f),new Vector3(.48f,.048f,.056f),metal);
            var jaw=Part("Wrench jaw",tool.transform.position+east*.21f,new Vector3(.13f,.057f,.14f),metal);
            jaw.transform.SetParent(tool.transform,true);
            assetPlate=Part("Protected asset ID plate",P(.81f,-.89f,3.35f),new Vector3(.43f,.18f,.025f),cream);
            radio=Part("Site radio",P(-.92f,.68f,4.17f),new Vector3(.19f,.34f,.14f),ink);
            Part("Radio mounting post",P(-.92f,.74f,3.61f),new Vector3(.09f,.94f,.08f),metal);
            Part("Radio aerial",radio.transform.position+Up*.26f-east*.062f,new Vector3(.021f,.24f,.021f),ink);
            Part("Radio display",radio.transform.position-north*.075f+Up*.05f,new Vector3(.13f,.085f,.012f),teal);
            acknowledgement=Part("Alarm acknowledged lamp",radio.transform.position-north*.08f+Up*.13f,new Vector3(.04f,.03f,.018f),amber);
            targets=new[]{workOrder.transform.position,cordonPost.transform.position,damaged.transform.position,
                gate.position-north*.53f+Up*.05f,tool.transform.position,radio.transform.position};
        }
        void ResetProps()
        {
            if(fieldZone>0){foreach(var g in recordMarkers)g.SetActive(false);return;}
            barrier.SetActive(false); lockTag.SetActive(false); tool.SetActive(true); acknowledgement.SetActive(false);
            gate.rotation=Quaternion.AngleAxis(65,Up)*gateClosed;
        }
        void ResolveProp()
        {
            if(fieldZone>0){recordMarkers[lesson.Step].SetActive(true);return;}
            switch(lesson.Step) {
                case 1: barrier.SetActive(true); break;
                case 2: lockTag.SetActive(true); break;
                case 3: gate.rotation=gateClosed; break;
                case 4: tool.SetActive(false); break;
                case 5: acknowledgement.SetActive(true); break;
            }
        }
        bool Practical => lesson.Step<6 && lesson.Phase!=Stage.Brief && lesson.Phase!=Stage.Result && lesson.Phase!=Stage.Assessment;
        void SetShot(bool snap=false)
        {
            bool wide=!Practical;
            focusGoal=wide ? P(.75f,0,1.70f) : Point();
            if(Practical && lesson.Step==3) focusGoal+=Up*.02f;
            var offset=east*.86f-north*1.22f+Up*(Practical && lesson.Step==4 ? 1.35f : .83f);
            eyeGoal=Quaternion.AngleAxis(orbit,Up)*offset.normalized*14;
            if(snap) { focus=focusGoal; cam.transform.position=focus+eyeGoal; cam.transform.LookAt(focus); }
            if(snap) cam.orthographicSize=ShotSize();
        }
        Vector3 Point() => fieldZone==0 && lesson.Phase==Stage.Record && lesson.Step==4 ? assetPlate.transform.position : targets[lesson.Step];
        float ShotSize()
        {
            float width=Practical ? Width[lesson.Step] : 7.7f;
            return Mathf.Max(width*.70f,width/Mathf.Max(.35f,cam.aspect))*zoom;
        }
        void LateUpdate()
        {
            if(!cam || targets==null) return;
            float t=1-Mathf.Exp(-Time.unscaledDeltaTime*9);
            focus=Vector3.Lerp(focus,focusGoal,t);
            cam.transform.position=Vector3.Lerp(cam.transform.position,focus+eyeGoal,t);
            cam.transform.LookAt(focus);
            cam.orthographicSize=Mathf.Lerp(cam.orthographicSize,ShotSize(),t);
#if UNITY_WEBGL && !UNITY_EDITOR
            if(lesson.Phase==Stage.Locate || lesson.Phase==Stage.Record) {
                var p=cam.WorldToViewportPoint(Point());
                HeightsPin(p.x,1-p.y,p.z>0 && p.x>.035 && p.x<.965 && p.y>.05 && p.y<.95 ? 1 : 0);
            } else HeightsPin(0,0,0);
#endif
        }
        [Preserve] public void Command(string command)
        {
            if(targets==null) return;
            switch(command) {
                case "sync": Publish(); return;
                case "begin": if(lesson.Phase!=Stage.Brief && lesson.Phase!=Stage.Result)return; lesson.Start(); ResetProps(); break;
                case "inspect": if(lesson.Phase!=Stage.Locate)return; lesson.Inspect(); break;
                case "next": if(lesson.Phase!=Stage.Debrief)return; lesson.Continue(); break;
                case "retry": if(lesson.Phase!=Stage.Result)return; lesson.BeginTest(); break;
                case "left": orbit=Mathf.Clamp(orbit-18,-72,72); SetShot(); return;
                case "right": orbit=Mathf.Clamp(orbit+18,-72,72); SetShot(); return;
                case "zoom": zoom=zoom<.90f ? 1 : .75f; SetShot(); return;
                default:
                    if(command.StartsWith("record:")){
                        if(lesson.Phase!=Stage.Record)return;
                        if(!lesson.Record(command.Substring(7))){wrong=3; Publish();return;}
                        break;
                    }
                    if(!command.StartsWith("answer:") || !int.TryParse(command.Substring(7),out int n) || n<0 || n>=3) return;
                    if(lesson.Phase!=Stage.Decide && lesson.Phase!=Stage.Assessment) return;
                    var phase=lesson.Phase;
                    int chosen=lesson.Order[n];
                    if(!lesson.Answer(n)) { wrong=chosen; Publish(); return; }
                    if(phase==Stage.Decide) ResolveProp();
                    break;
            }
            wrong=-1; zoom=1; orbit=0; SetShot(); Publish();
        }
        void Publish()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            bool exam=lesson.Phase==Stage.Assessment, result=lesson.Phase==Stage.Result;
            HeightsPublish(JsonUtility.ToJson(new View { phase=lesson.Phase.ToString(),step=lesson.Step,number=lesson.Number,
                question=exam ? lesson.Paper[lesson.Number] : -1,misses=lesson.Misses,attempts=lesson.Attempts,
                order=lesson.Order,correct=result ? lesson.Correct : 0,incorrectChoice=wrong,
                tag=lesson.Phase==Stage.Record?lesson.Tag:"",paper=result ? lesson.Paper : Array.Empty<int>(),given=result ? lesson.Given : Array.Empty<int>() }));
#endif
        }
    }
}
