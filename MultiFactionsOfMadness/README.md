TemplateService.GetAll<T> returns all blueprints of type T from TemplateCollectionService.AllTemplates.

This goes through AllTemplates, and calls Blueprint.GetSpecs(List<T> list) on each blueprint, which adds all specs of type T to the list.

TemplateService::GetSingle<T> ensures that there is exactly one spec of type T in AllTemplates, and returns it. If there are zero or more than one, it throws an exception.

We cannot patch either of these methods, because they are generic.

We also cannot patch Blueprint.GetSpecs<T>(List<T> specs), because it is also generic.

Blueprint.Specs is public though, so maybe we can do something with that?
