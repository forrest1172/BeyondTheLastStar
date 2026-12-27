using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeyondTheLastStar.Vents
{
    public sealed class VentNetwork : MonoBehaviour
    {
        [Serializable] public class Node { public string id; public Vector3 p; }
        [Serializable] public class Link { public int a,b; }
        [Serializable] public class Port { public string label,cover; public int node,side,deck; }
        [Serializable] public class Map { public Node[] nodes; public Link[] links; public Port[] ports; }
        public TextAsset routes;
        public GameObject[] covers;
        public Map Graph {get;private set;}
        public event Action<int,bool> CoverChanged;
        List<int>[] edges;
        void Awake()=>Load();
        public void Load()
        {
            Graph=JsonUtility.FromJson<Map>(routes.text);
            edges=new List<int>[Graph.nodes.Length];
            for(int i=0;i<edges.Length;i++)edges[i]=new List<int>();
            foreach(var l in Graph.links){edges[l.a].Add(l.b);edges[l.b].Add(l.a);}
        }
        public Vector3 Point(int node)=>transform.TransformPoint(Graph.nodes[node].p);
        public Vector3 Socket(int id)=>Point(Graph.ports[id].node);
        public Vector3 Inboard(int id)=>-transform.right*Graph.ports[id].side;
        public Vector3 Standing(int id)=>Socket(id)+Inboard(id)*1.04f+transform.up*.31f;
        public bool IsOpen(int id)=>!covers[id].activeSelf;
        public void SetOpen(int id,bool open)
        {
            if(IsOpen(id)==open)return;
            covers[id].SetActive(!open);
            CoverChanged?.Invoke(id,open);
        }
        public int Nearest(Vector3 pos,float max)
        {
            int found=-1;
            for(int i=0;i<covers.Length;i++){
                float dist=(Socket(i)-pos).magnitude;
                if(dist<max&&Vector3.Dot(pos-Socket(i),Inboard(i))>0){max=dist;found=i;}
            }
            return found;
        }
        public int[] Route(int start,int end)
        {
            int a=Graph.ports[start].node,b=Graph.ports[end].node;
            var prev=new int[edges.Length];Array.Fill(prev,-1);
            var q=new Queue<int>();prev[a]=a;q.Enqueue(a);
            while(q.Count>0){
                int u=q.Dequeue();if(u==b)break;
                foreach(var v in edges[u])if(prev[v]<0){prev[v]=u;q.Enqueue(v);}
            }
            if(prev[b]<0)return Array.Empty<int>();
            var result=new List<int>();
            for(int u=b;u!=a;u=prev[u])result.Add(u);
            result.Add(a);result.Reverse();return result.ToArray();
        }
        public sealed class Travel
        {
            readonly VentNetwork graph;
            public readonly int start,end;
            readonly int[] path;
            int segment;
            float distance;
            public Vector3 position,forward;
            public bool AtStart=>segment==0&&distance<=.001f;
            public bool Arrived=>segment==path.Length-1;
            public Travel(VentNetwork graph,int start,int end){
                this.graph=graph;this.start=start;this.end=end;
                path=graph.Route(start,end);
                if(path.Length<2)throw new ArgumentException("Choose a connected second hatch");
                position=graph.Socket(start);forward=-graph.Inboard(start);
            }
            public void Advance(float amount){
                if(amount==0)return;
                if(!graph.IsOpen(start)&&AtStart)return;
                if(amount<0&&distance<=0&&segment>0){
                    segment--;distance=Vector3.Distance(graph.Point(path[segment]),graph.Point(path[segment+1]));
                }
                if(Arrived)return;
                var p=graph.Point(path[segment]);var v=graph.Point(path[segment+1])-p;
                float length=v.magnitude;
                distance=Mathf.Clamp(distance+amount,0,length);
                if(segment==path.Length-2&&!graph.IsOpen(end)&&distance>length-.62f)distance=length-.62f;
                forward=v.normalized;position=p+forward*distance;
                if(distance>=length){segment++;distance=0;}
            }
            public bool AtExitCover=>Vector3.Distance(position,graph.Socket(end))<.88f;
        }
    }
}
