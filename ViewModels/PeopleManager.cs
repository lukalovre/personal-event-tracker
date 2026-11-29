using System;
using System.Collections.Generic;
using System.Linq;
using EventTracker.Models;
using EventTracker.Repositories;
using EventTracker.ViewModels.Extensions;
using Repositories;

namespace EventTracker.ViewModels;

public class PeopleManager
{
    private static PeopleManager? _instance;
    private readonly IDatasource _datasource;

    private PeopleManager(IDatasource datasource)
    {
        _datasource = datasource;
    }

    public static PeopleManager Instance => _instance
        ?? throw new InvalidOperationException("PeopleManager must be initialized with the application datasource.");

    public static void Initialize(IDatasource datasource)
    {
        _instance = new PeopleManager(datasource);
    }

    private List<Person> PeopleList => _datasource.GetList<Person>(Helpers.GetClassName<Person>());

    public List<PersonComboBoxItem> GetComboboxList()
    {
        return PeopleList
            .Select(o => new PersonComboBoxItem(o.ID, o.FirstName, o.LastName, o.Nickname))
            .ToList();
    }

    public string GetDisplayNames(string idStringList)
    {
        if (string.IsNullOrWhiteSpace(idStringList))
        {
            return string.Empty;
        }

        var idList = idStringList.Split(',').Select(o => int.Parse(o));

        var result = string.Empty;

        foreach (var id in idList)
        {
            result = result + ", " + GetDisplayName(id);
        }

        return result.TrimStart(", ");
    }

    public string GetDisplayName(int id)
    {
        var person = PeopleList.First(o => o.ID == id);

        if (!string.IsNullOrWhiteSpace(person.Nickname))
        {
            return person.Nickname;
        }

        return $"{person.FirstName} {person.LastName}";
    }
}