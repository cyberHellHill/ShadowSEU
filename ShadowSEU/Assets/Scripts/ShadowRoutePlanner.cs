using System.Collections.Generic;
using UnityEngine;

namespace ShadowSEU
{
    // A small, bounded ground search handles places the player's trail cannot
    // directly see, such as the far side of a stair handrail. No baked nav data.
    internal static class ShadowRoutePlanner
    {
        private const float Cell = .45f;
        private const int Radius = 9;
        private const int Limit = 512;
        private static readonly Vector2Int[] Directions = {
            Vector2Int.right,Vector2Int.left,Vector2Int.up,Vector2Int.down
        };
        private sealed class Node
        {
            internal Vector3 point;
            internal int x,z,parent;
            internal float cost,score;
            internal bool closed;
        }

        internal static bool ClearBody(Vector3 from, Vector3 target, CharacterController body)
        {
            if (Mathf.Abs(target.y - from.y) > .55f) return false;
            float radius = body.radius + body.skinWidth;
            Vector3 lower = Vector3.up * (body.stepOffset + radius + body.skinWidth);
            Vector3 upper = body.center + Vector3.up * (body.height * .5f - radius);
            if (Physics.CheckCapsule(target + lower,target + upper,radius,1,QueryTriggerInteraction.Ignore)) return false;
            Vector3 delta = target-from;
            return delta.sqrMagnitude < .01f || !Physics.CapsuleCast(from + lower,from + upper,radius,
                delta.normalized,out _,delta.magnitude,1,QueryTriggerInteraction.Ignore);
        }

        internal static bool TryPlan(CharacterController body, Vector3 goal, List<Vector3> result)
        {
            result.Clear();Vector3 start=body.transform.position;
            var nodes=new List<Node>(128);
            var lookup=new Dictionary<Vector3Int,int>();
            nodes.Add(new Node {point=start,parent=-1,score=Vector3.Distance(start,goal)});
            lookup.Add(new Vector3Int(0,0,Mathf.RoundToInt(start.y/.18f)),0);
            for(int expanded=0;expanded<Limit;expanded++)
            {
                int best=-1;float score=float.PositiveInfinity;
                for(int i=0;i<nodes.Count;i++)if(!nodes[i].closed&&nodes[i].score<score){best=i;score=nodes[i].score;}
                if(best<0)return false;
                Node node=nodes[best];node.closed=true;
                Vector3 gap=goal-node.point;
                if(new Vector2(gap.x,gap.z).magnitude<Cell*1.25f && ClearBody(node.point,goal,body))
                {
                    result.Add(goal);
                    for(int index=best;nodes[index].parent>=0;index=nodes[index].parent)result.Add(nodes[index].point);
                    result.Reverse();return true;
                }
                foreach(var direction in Directions)
                {
                    int x=node.x+direction.x,z=node.z+direction.y;
                    if(x*x+z*z>Radius*Radius)continue;
                    Vector3 candidate=new Vector3(start.x+x*Cell,node.point.y,start.z+z*Cell);
                    float lift=body.stepOffset+.15f;
                    if(!Physics.Raycast(candidate+Vector3.up*lift,Vector3.down,out var hit,lift+.45f,1,
                        QueryTriggerInteraction.Ignore)||hit.normal.y<.64f)continue;
                    candidate.y=hit.point.y+body.height*.5f-body.center.y+body.skinWidth;
                    float rise=candidate.y-node.point.y;
                    if(rise>body.stepOffset+.025f||rise<-.45f||!ClearBody(node.point,candidate,body))continue;
                    var key=new Vector3Int(x,z,Mathf.RoundToInt(candidate.y/.18f));
                    float cost=node.cost+Vector3.Distance(node.point,candidate);
                    if(lookup.TryGetValue(key,out int old))
                    {
                        if(nodes[old].closed||nodes[old].cost<=cost)continue;
                        nodes[old].cost=cost;nodes[old].score=cost+Vector3.Distance(candidate,goal);nodes[old].parent=best;
                    }
                    else if(nodes.Count<Limit)
                    {
                        lookup.Add(key,nodes.Count);nodes.Add(new Node {point=candidate,x=x,z=z,parent=best,
                            cost=cost,score=cost+Vector3.Distance(candidate,goal)});
                    }
                }
            }
            return false;
        }
    }
}
