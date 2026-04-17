using UnityEngine;

public class DamageTester : MonoBehaviour
{
    public AttributesManager playerAtm;
    public AttributesManager enemyAtm;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.C))
        {
            playerAtm.DealDamage(enemyAtm.gameObject);
        }

        if (Input.GetKeyDown(KeyCode.V))
        {
            enemyAtm.DealDamage(playerAtm.gameObject);
        }
    }
}
