using UnityEngine;
public class CinematiqueInverseGeo : MonoBehaviour
{
    [Header("Articulations")]
    public ArticulationBody baseRobot;
    public ArticulationBody epaule;
    public ArticulationBody coude;
    public ArticulationBody poignet;

    [Header("Cible")]
    public Transform cible;
    public float decalageHauteur = 2f;
    public bool brasVersArriere = false;

    [Header("Orientation de l'outil (dans le plan du bras)")]
    public float inclinaisonOutil = 180f;

    [Header("Mouvement")]
    public float vitesse = 45f;

    private CinematiqueDirecte directe;
    private float[] anglesCibles;

    void Start()
    {
        directe = GetComponent<CinematiqueDirecte>();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space) && cible != null)
            AllerVers(cible.position + Vector3.up * decalageHauteur);
    }

    void FixedUpdate()
    {
        if (anglesCibles == null) return;

        bool arrive = Bouger(baseRobot, anglesCibles[0]) & Bouger(epaule, anglesCibles[1]) & Bouger(coude, anglesCibles[2]) & Bouger(poignet, anglesCibles[3]);

        if (arrive) anglesCibles = null;
    }

    public bool AllerVers(Vector3 positionMonde)
    {
        float[] solution = Inverse(positionMonde);
        if (solution == null) return false;

        Debug.Log("Objectifs des angles : " + solution[0] + " / " + solution[1] + " / " + solution[2] + " / " + solution[3]);

        anglesCibles = solution;
        return true;
    }

    private bool Bouger(ArticulationBody articulation, float angleCible)
    {
        ArticulationDrive drive = articulation.xDrive;
        drive.target = Mathf.MoveTowards(drive.target, angleCible, vitesse * Time.fixedDeltaTime);
        articulation.xDrive = drive;
        return drive.target == angleCible;
    }

    private float[] Inverse(Vector3 cibleMonde)
    {
        Transform racine = baseRobot.transform.parent;
        Matrix4x4 tRacine = Matrix4x4.Translate(racine.position) * Matrix4x4.Rotate(racine.rotation);
        Vector3 cibleDepuisBase = tRacine.inverse.MultiplyPoint3x4(cibleMonde) - directe.racineVersBase;

        float angleBase = Mathf.Atan2(cibleDepuisBase.x, cibleDepuisBase.z);
        if (brasVersArriere) angleBase += Mathf.PI;

        Matrix4x4 versRepereBase = directe.rotationInitBase.inverse * CinematiqueDirecte.RotationY(-angleBase);
        Vector3 epauleVersCible = versRepereBase.MultiplyPoint3x4(cibleDepuisBase) - directe.baseVersEpaule;

        if (Mathf.Abs(epauleVersCible.x) > 0.05f)
            Debug.LogWarning("La cible n'est pas dans le plan du bras (x = " + epauleVersCible.x + ")");

        float cx = epauleVersCible.y;
        float cy = epauleVersCible.z;

        float L1 = directe.epauleVersCoude.magnitude;
        float L2 = directe.coudeVersPoignet.magnitude;
        float L3 = directe.poignetVersEffecteur.magnitude;

        float thetaOutil = (brasVersArriere ? -inclinaisonOutil : inclinaisonOutil) * Mathf.Deg2Rad;

        float[] solution = ResoudrePlan(cx, cy, thetaOutil, angleBase, L1, L2, L3);

        if (solution == null)
            Debug.LogWarning("Aucune solution");

        return solution;
    }

    private float[] ResoudrePlan(float cx, float cy, float thetaOutil, float angleBase, float L1, float L2, float L3)
    {
        float wx = cx - L3 * Mathf.Cos(thetaOutil);
        float wy = cy - L3 * Mathf.Sin(thetaOutil);

        float D = Mathf.Sqrt(wx * wx + wy * wy);
        float phi = Mathf.Atan2(wy, wx);

        if (D < 0.001f || D > L1 + L2 || D < Mathf.Abs(L2 - L1)) return null;

        float alpha = Mathf.Acos(Mathf.Clamp((L1 * L1 + D * D - L2 * L2) / (2 * L1 * D), -1f, 1f));
        float beta = Mathf.Acos(Mathf.Clamp((L1 * L1 + L2 * L2 - D * D) / (2 * L1 * L2), -1f, 1f));

        float[] meilleureSolution = null;
        float meilleurDeplacement = float.MaxValue;

        for (int signe = -1; signe <= 1; signe += 2)
        {
            float q1 = phi + signe * alpha;
            float q2 = signe * (beta - Mathf.PI);

            float aBase = angleBase * Mathf.Rad2Deg;
            float aEpaule = q1 * Mathf.Rad2Deg;
            float aCoude = q2 * Mathf.Rad2Deg;
            float aPoignet = (thetaOutil - q1 - q2) * Mathf.Rad2Deg;

            if (!AjusterAngle(baseRobot, ref aBase) || !AjusterAngle(epaule, ref aEpaule) || !AjusterAngle(coude, ref aCoude) || !AjusterAngle(poignet, ref aPoignet)) continue;

            float deplacement = Mathf.Abs(aEpaule - epaule.xDrive.target) + Mathf.Abs(aCoude - coude.xDrive.target) + Mathf.Abs(aPoignet - poignet.xDrive.target);

            if (deplacement < meilleurDeplacement)
            {
                meilleurDeplacement = deplacement;
                meilleureSolution = new float[] { aBase, aEpaule, aCoude, aPoignet };
            }
        }

        return meilleureSolution;
    }

    private bool AjusterAngle(ArticulationBody articulation, ref float angle)
    {
        ArticulationDrive drive = articulation.xDrive;
        angle = drive.target + Mathf.DeltaAngle(drive.target, angle);

        if (articulation.twistLock != ArticulationDofLock.LimitedMotion) return true;

        for (int tour = -1; tour <= 1; tour++)
        {
            float essai = angle + 360f * tour;
            if (essai >= drive.lowerLimit - 0.01f && essai <= drive.upperLimit + 0.01f)
            {
                angle = essai;
                return true;
            }
        }
        return false;
    }
}