using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using static System.Net.Mime.MediaTypeNames;

[GlobalClass]
public partial class NumMap : Resource
{
	private Dictionary<int, Dictionary<int, Int64>> Map = new Dictionary<int, Dictionary<int, Int64>>();

	public Int64 get_(int x, int y) { return Map[x][y]; }
	public void set_(int x, int y, Int64 val)
	{
		if (!Map.ContainsKey(x))
		{ Map[x] = new Dictionary<int, Int64>(); }
		Map[x][y] = val;
	}

	public bool get_cell(int x, int y, int index) { return ((Map[x][y] >> index) & 1) != 0; }
	public void set_cell(int x, int y, int index) { Map[x][y] |= (1 << index); }
	public void reset_cell(int x, int y, int index) { Map[x][y] &= ~(1 << index); }
	public void toggle_cell(int x, int y, int index) { Map[x][y] ^= 1 << index; }
	
	public void read_template(string path) 
	{
		Vector2I pos;

		try 
		{
			string[] lines = File.ReadAllLines(path);
			foreach (var line in lines)
			{
				var data = line.Split('|');
				pos = new Vector2I(data[0].ToInt(), data[1].ToInt());
				set_(pos.X,pos.Y, Convert.ToInt64(data[2]));
			}
		}
		catch (IOException e) 
		{
		} 
	}
	
}
