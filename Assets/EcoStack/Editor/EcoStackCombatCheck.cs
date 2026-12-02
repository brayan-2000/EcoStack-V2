using UnityEditor;
using UnityEngine;
using System;
namespace EcoStack.Editor
{
    public static class EcoStackCombatCheck
    {
        [MenuItem("Eco-Stack/Verificar juego, mejoras y recursos V6")]
        public static void Run()
        {
            Require(Mathf.Abs(EcoStackGame.SegmentHit(Vector3.zero,Vector3.right*10,Vector3.right*5,1)-.4f)<.0001f,"Impacto frontal");
            Require(EcoStackGame.SegmentHit(Vector3.zero,Vector3.right*10,new Vector3(5,2,0),1)<0,"Proyectil que pasa al lado");
            Require(EcoStackGame.SegmentHit(Vector3.zero,Vector3.right*10,Vector3.left*5,1)<0,"Objetivo detrás");
            Require(EcoStackGame.SegmentHit(Vector3.zero,Vector3.right,Vector3.right*5,1)<0,"Objetivo fuera del segmento");
            Require(EcoStackGame.SegmentHit(Vector3.zero,Vector3.zero,Vector3.zero,1)==0,"Origen dentro del objetivo");
            Require(EcoStackGame.SegmentHit(Vector3.zero,Vector3.zero,Vector3.right*5,1)<0,"Segmento sin movimiento");
            Require(Mathf.Abs(EcoStackGame.SegmentHit(Vector3.zero,Vector3.right*10,new Vector3(5,1,0),1)-.5f)<.0001f,"Impacto tangente");
            Require(EcoStackGame.UpgradeLimit(0)==5 && EcoStackGame.UpgradeLimit(2)==3,"Límites de mejoras");
            Require(EcoStackGame.UpgradePrice(0,0)==40 && EcoStackGame.UpgradePrice(1,2)==120 &&
                EcoStackGame.UpgradePrice(2,2)==30 && EcoStackGame.UpgradePrice(3,2)==180,"Costos de mejoras");
            Require(EcoStackGame.WeaponDamage(0,0)==32 && EcoStackGame.WeaponDamage(1,0)==18 &&
                EcoStackGame.WeaponDamage(1,3)==36 && EcoStackGame.WeaponDamage(0,99)==50,"Daño y límite de nivel");
            Require(Mathf.Approximately(EcoStackGame.AimAssistTolerance(1,.5f),1.25f) &&
                Mathf.Approximately(EcoStackGame.AimAssistTolerance(-1,2),.5f),"Límite de asistencia de apuntado");
            const string mainScene="Assets/EcoStack/Scenes/EcoStack_Editable_V6.unity";
            EditorBuildSettingsScene[] buildScenes=EditorBuildSettings.scenes;
            Require(buildScenes.Length>0 && buildScenes[0].enabled && buildScenes[0].path==mainScene,"Escena principal de Build Settings");
            Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(mainScene)!=null,"Escena editable guardada");
            foreach(string asset in new string[]{"RoundedBox","Rock","Canopy","Puddle","Leaf","Ring"})
                Require(Resources.Load<GameObject>("Models/"+asset)!=null,"Modelo "+asset);
            foreach(string asset in new string[]{"MetalPlates","RustSurface","StonePath","MetalPlatesNormal","RustSurfaceNormal","StonePathNormal"})
                Require(Resources.Load<Texture2D>(asset)!=null,"Textura "+asset);
            Require(Resources.Load<Material>("EcoStackLit")!=null,"Material URP");
            Require(Resources.Load<Shader>("EcoStackGlass")!=null,"Shader del escudo");
            Require(Resources.Load<AudioClip>("EcoStack_Fabrica_Nocturna")!=null,"Música de combate");
            Require(Resources.Load<AudioClip>("Musica_Derrota")!=null,"Música de derrota");
            EditorUtility.DisplayDialog("Comprobación Eco-Stack","Impactos, mejoras, daño, apuntado, escena de build y recursos principales están correctos. Esto no sustituye probar el juego en Play y en una build.","Aceptar");
        }
        static void Require(bool condition,string check)
        {
            if(!condition) throw new Exception("EcoStack V6: falla "+check);
        }
    }
}
