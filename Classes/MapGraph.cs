using Godot;
using QuikGraph;
using QuikGraph.Algorithms;
using QuikGraph.Collections;
using System;
using System.IO;
using System.Reflection.Metadata.Ecma335;
using static Godot.OpenXRCompositionLayer;
using static Godot.Projection;

enum NODES 
{
	N_Exit,
	N_Collectible,
	N_Item,
	N_Section,
	N_Key,
	N_EnemySpawnRoom,
}

public partial class M_Edge : UndirectedEdge<string>
{
	public M_Edge(string a, string b)
	: base(a, b) {}
}


[GlobalClass]
public partial class MapGraph : Resource // 
{
	 
	private UndirectedGraph<string, M_Edge> SRC;



	public UndirectedGraph<string, M_Edge> getMap() { return SRC; }
	public string addNode(string name) { string result = name; SRC.AddVertex(result); return result; }
	public void addNode_to(string name, string neighbour) 
	{
		SRC.AddEdge(new M_Edge(addNode(name), neighbour));
	}
	public void delNode(string name) { SRC.RemoveVertex(name); }
	public void addEdge(string a, string b) { SRC.AddEdge(new M_Edge(a, b)); }
	public string insertbetween(string a, string b, string name)
	{
		M_Edge torem;
		string c = name;
		if (SRC.TryGetEdge(a, b, out torem)) { GD.Print("Could not find path between Map Nodes, while trying to insert :P"); return null; }
		SRC.RemoveEdge(torem);
		addEdge(a, c);
		addEdge(b, c);
		return c;
	}
	public string merge_into_one(string a, string b, string name) 
	{
		addNode(name);
		foreach (string d in SRC.AdjacentVertices(a)) { addEdge(name, d); }
		foreach (string d in SRC.AdjacentVertices(b)) { addEdge(name, d); }
		delNode(a);
		delNode(b);
		return name;
	}

	public void getfromFile(string path = "./Maps/base.mg") 
	{
		try
		{
			if (path == null) return;
			using (StreamReader reader = new StreamReader(path))
			{
				string line;
				while ((line = reader.ReadLine()) != null)
				{
					var parts = line.Split(' ');
					switch (parts[0])
					{
						case "v":
							addNode(parts[1]);
							break;
						case "e":
							addEdge(parts[1], parts[2]);
							break;
						case "@":
							return;
							break;
						case "#":
							break;
						default:
							break;
					}
				}
			}
		} catch 
		{
			GD.Print("Couldn't read the map template from file: " + path);
			return;
		}

	}


	// WARNING: hard things probably

	

	public virtual void grow_from_the_base() 
	{
		
	}

}
