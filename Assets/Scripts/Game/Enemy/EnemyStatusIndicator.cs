// 敌人头顶状态指示器："危"（濒死，袖剑可处决）与"!"（攻击前摇）
// 挂在敌人预制体下，带两个默认隐藏的世界空间 TMP 子物体。
// 显隐全部由事件（受击/前摇/死亡）驱动，不做每帧轮询。
using TMPro;
using UnityEngine;

namespace ProjectBlood
{
    public class EnemyStatusIndicator : MonoBehaviour
    {
        [Tooltip("濒死提示文本（默认显示\"危\"），留空时按子物体名 DangerText 自动查找")]
        [SerializeField] private TMP_Text dangerText;

        [Tooltip("攻击前摇提示文本，留空时按子物体名 WindupText 自动查找")]
        [SerializeField] private TMP_Text windupText;
        [SerializeField, Min(1f), Tooltip("黑夜关感叹号的 HDR 亮度倍率")]
        private float darkWindupIntensity = 4f;
        private Material windupMaterial;
        private Color originalFace;

        private void Awake()
        {
            if (dangerText == null) dangerText = transform.Find("DangerText")?.GetComponent<TMP_Text>();
            if (windupText == null) windupText = transform.Find("WindupText")?.GetComponent<TMP_Text>();
            HideAll();
        }

        private void OnDisable() => HideWindup();

        public void ShowDanger()
        {
            if (dangerText != null) dangerText.gameObject.SetActive(true);
        }

        public void HideDanger()
        {
            if (dangerText != null) dangerText.gameObject.SetActive(false);
        }

        public void ShowWindup()
        {
            if (!windupText) return;
            windupText.gameObject.SetActive(true);
            if (!DarkLevelController.IsDarkLevel) return;

            // TMP 顶点色会被限制到 0–1。只调该文本由 TMP 管理的材质实例，保留原色和透明度。
            if (!windupMaterial)
            {
                windupMaterial = windupText.fontMaterial;
                originalFace = windupMaterial.GetColor(ShaderUtilities.ID_FaceColor);
            }
            var face = originalFace * darkWindupIntensity;
            face.a = originalFace.a;
            windupMaterial.SetColor(ShaderUtilities.ID_FaceColor, face);
        }

        public void HideWindup()
        {
            if (windupMaterial) windupMaterial.SetColor(ShaderUtilities.ID_FaceColor, originalFace);
            if (windupText != null) windupText.gameObject.SetActive(false);
        }

        public void HideAll()
        {
            HideDanger();
            HideWindup();
        }
    }
}
