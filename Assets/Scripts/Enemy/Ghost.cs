using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Ghost : Enemy
{
    public float screamRange = 12f;
    bool hasScreamed;

    protected override void Update()
    {
        base.Update();

        if (!hasScreamed && player != null)
        {
            float dist = Vector3.Distance(transform.position, player.transform.position);
            if (dist <= screamRange)
            {
                hasScreamed = true;
                GameAudio.Play("SFX_Enemy_Bomber_Scream", 0.9f, "BOMBER SCREAM");
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (!hasScreamed)
            {
                hasScreamed = true;
                GameAudio.Play("SFX_Enemy_Bomber_Scream", 0.9f, "BOMBER SCREAM");
            }
            EnemyHealth enemyHealth = GetComponent<EnemyHealth>();
            enemyHealth.SelfDestruct();
        }
    }
}
