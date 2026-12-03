using GreatCurrency.BLL.Constants;
using GreatCurrency.BLL.Interfaces;
using GreatCurrency.BLL.Models;
using GreatCurrency.BLL.Models.MyfinModels;

namespace GreatCurrency.BLL.Services
{
	/// <inheritdoc cref="ISaveMyfinAPICurrencyService"/>
	public class SaveMyfinAPICurrencyService : ISaveMyfinAPICurrencyService
	{
		private readonly ICityService _cityService;
		private readonly IMyfinAPIService _myfinAPIService;
		private readonly IServiceCurrencyService _serviceCurrencyService;
		private readonly ISCRequestService _sCRequestService;
		private readonly ICSCurrencyService _cSCurrencyService;
		private readonly IRequestService _requestService;
		private readonly IBankService _bankService;
		private readonly ICurrencyService _currencyService;
		private readonly ICheckCurrency _checkCurrency;
		private readonly IBankDepartmentService _bankDepartmentService;
		private readonly IBestCurrencyService _bestCurrencyService;

		public SaveMyfinAPICurrencyService(
			ICityService cityService,
			IMyfinAPIService myfinAPIService,
			IServiceCurrencyService serviceCurrencyService,
			ISCRequestService sCRequestService,
			ICSCurrencyService cSCurrencyService,
			IRequestService requestService,
			IBankService bankService,
			ICurrencyService currencyService,
			ICheckCurrency checkCurrency,
			IBankDepartmentService bankDepartmentService,
			IBestCurrencyService bestCurrencyService)
		{
			_cityService = cityService ?? throw new ArgumentNullException(nameof(cityService));
			_myfinAPIService = myfinAPIService ?? throw new ArgumentNullException(nameof(myfinAPIService));
			_serviceCurrencyService = serviceCurrencyService ?? throw new ArgumentNullException(nameof(serviceCurrencyService));
			_sCRequestService = sCRequestService ?? throw new ArgumentNullException(nameof(sCRequestService));
			_cSCurrencyService = cSCurrencyService ?? throw new ArgumentNullException(nameof(cSCurrencyService));
			_requestService = requestService ?? throw new ArgumentNullException(nameof(requestService));
			_bankService = bankService ?? throw new ArgumentNullException(nameof(bankService));
			_currencyService = currencyService ?? throw new ArgumentNullException(nameof(currencyService));
			_checkCurrency = checkCurrency ?? throw new ArgumentNullException(nameof(checkCurrency));
			_bankDepartmentService = bankDepartmentService ?? throw new ArgumentNullException(nameof(bankDepartmentService));
			_bestCurrencyService = bestCurrencyService ?? throw new ArgumentNullException(nameof(bestCurrencyService));
		}

		public async Task GetAndSaveAsync(int mainBankId, string login, string password)
		{
			var cities = await _cityService.GetAllCitiesAsync();
			if (cities.Count != 0)
			{
				var authorize = await _myfinAPIService.GetBearerToken(login, password);

				var myfinCities = await _myfinAPIService.GetAllCities(authorize.token);

				foreach (var city in cities)
				{
					var checkCity = myfinCities.FirstOrDefault(c => c.name == city.CityName);

					if (checkCity != null)
					{
						var currencies = await _myfinAPIService.GetRateCurrenciesByCity(authorize.token, checkCity.id);

						var services = await _serviceCurrencyService.GetAllServicesAsync();

						if (services.Count != 0)
						{

							var servicesCurrencies = new List<MyfinAPICurrencyRates>();

							foreach (var service in services)
							{
								var serviceCurrency = currencies.FirstOrDefault(sc => sc.department_name == service.ServiceName);
								if (serviceCurrency != null)
								{
									servicesCurrencies.Add(serviceCurrency);
									currencies.Remove(serviceCurrency);
								}
							}

							if (servicesCurrencies.Count != 0)
							{
								var sCRequest = new SCRequestDto { IncomingDate = DateTime.Now };
								var sCRequestId = await _sCRequestService.AddRequestAsync(sCRequest);

								foreach (var currency in servicesCurrencies)
								{
									var serviceModel = await _serviceCurrencyService.GetServiceByNameAsync(currency.department_name);

									var USDrates = currency.rates.FirstOrDefault(c => c.currency.code == RatesConstant.USD);
									var EURrates = currency.rates.FirstOrDefault(c => c.currency.code == RatesConstant.EUR);
									var RUBrates = currency.rates.FirstOrDefault(c => c.currency.code == RatesConstant.RUB);
									var CNYrates = currency.rates.FirstOrDefault(c => c.currency.code == RatesConstant.CNY);
									var EURUSDrates = currency.rates.FirstOrDefault(c => c.currency.code == RatesConstant.EURUSD);
									var USDRUBrates = currency.rates.FirstOrDefault(c => c.currency.code == RatesConstant.USDRUB);
									var EURRUBrates = currency.rates.FirstOrDefault(c => c.currency.code == RatesConstant.EURRUB);									

									var newSCCurrency = new CSCurrencyDto
									{
										RequestId = sCRequestId,
										CurrencyServiceId = serviceModel.Id,
										USDBuyRate = USDrates.rate_buy,
										USDSaleRate = USDrates.rate_sell,
										EURBuyRate = EURrates.rate_buy,
										EURSaleRate = EURrates.rate_sell,
										RUBBuyRate = RUBrates.rate_buy,
										RUBSaleRate = RUBrates.rate_sell,
										CNYBuyRate = CNYrates == null ? 0 : CNYrates.rate_buy,
										CNYSellRate = CNYrates == null ? 0 : CNYrates.rate_sell,
										EURUSDBuyRate = EURUSDrates == null ? 0 : EURUSDrates.rate_buy,
										EURUSDSellRate = EURUSDrates == null ? 0 : EURUSDrates.rate_sell,
										USDRUBBuyRate = USDRUBrates == null ? 0 : USDRUBrates.rate_buy,
										USDRUBSellRate = USDRUBrates == null ? 0 : USDRUBrates.rate_sell,
										EURRUBBuyRate = EURRUBrates == null ? 0 : EURRUBrates.rate_buy,
										EURRUBSellRate = EURRUBrates == null ? 0 : EURRUBrates.rate_sell
									};

									await _cSCurrencyService.AddCurrencyAsync(newSCCurrency);
								}
							}
						}

						var newRequest = new RequestDto
						{
							IncomingDate = DateTime.Now
						};

						List<BestCurrencyDto> tableForCount = [];

						var requestId = await _requestService.AddRequestAsync(newRequest);

						foreach (var currency in currencies)
						{
							var bankId = await BankCheckOrSaveAsync(currency.bank.name);
							var departmentId = await DepartmentChekOrSaveAsync(
								currency.department_id,
								currency.department_name.Replace("\\", ""),
								currency.department_address.Replace("\\", ""),
								bankId,
								city.Id
								);

							var USDrates = currency.rates.FirstOrDefault(c => c.currency.code == RatesConstant.USD);
							var EURrates = currency.rates.FirstOrDefault(c => c.currency.code == RatesConstant.EUR);
							var RUBrates = currency.rates.FirstOrDefault(c => c.currency.code == RatesConstant.RUB);
							var CNYrates = currency.rates.FirstOrDefault(c => c.currency.code == RatesConstant.CNY);
							var EURUSDrates = currency.rates.FirstOrDefault(c => c.currency.code == RatesConstant.EURUSD);
							var USDRUBrates = currency.rates.FirstOrDefault(c => c.currency.code == RatesConstant.USDRUB);
							var EURRUBrates = currency.rates.FirstOrDefault(c => c.currency.code == RatesConstant.EURRUB);

							var newCurrency = new CurrencyDto
							{
								USDBuyRate = USDrates == null ? 0 : USDrates.rate_buy,
								USDSaleRate = USDrates == null ? 0 : USDrates.rate_sell,
								EURBuyRate = EURrates == null ? 0 : EURrates.rate_buy,
								EURSaleRate = EURrates == null ? 0 : EURrates.rate_sell,
								RUBBuyRate = RUBrates == null ? 0 : RUBrates.rate_buy,
								RUBSaleRate = RUBrates == null ? 0 : RUBrates.rate_sell,
								CNYBuyRate = CNYrates == null ? 0 : CNYrates.rate_buy,
								CNYSellRate = CNYrates == null ? 0 : CNYrates.rate_sell,
								EURUSDBuyRate = EURUSDrates == null ? 0 : EURUSDrates.rate_buy,
								EURUSDSellRate = EURUSDrates == null ? 0 : EURUSDrates.rate_sell,
								USDRUBBuyRate = USDRUBrates == null ? 0 : USDRUBrates.rate_buy,
								USDRUBSellRate = USDRUBrates == null ? 0 : USDRUBrates.rate_sell,
								EURRUBBuyRate = EURRUBrates == null ? 0 : EURRUBrates.rate_buy,
								EURRUBSellRate = EURRUBrates == null ? 0 : EURRUBrates.rate_sell,
								BankDepartmentId = departmentId,
								RequestId = requestId
							};

							tableForCount.Add(new BestCurrencyDto
							{
								USDBuyRate = USDrates == null ? 0 : USDrates.rate_buy,
								USDSaleRate = USDrates == null ? 0 : USDrates.rate_sell,
								EURBuyRate = EURrates == null ? 0 : EURrates.rate_buy,
								EURSaleRate = EURrates == null ? 0 : EURrates.rate_sell,
								RUBBuyRate = RUBrates == null ? 0 : RUBrates.rate_buy,
								RUBSaleRate = RUBrates == null ? 0 : RUBrates.rate_sell,
								CNYBuyRate = CNYrates == null ? 0 : CNYrates.rate_buy,
								CNYSellRate = CNYrates == null ? 0 : CNYrates.rate_sell,
								EURUSDBuyRate = EURUSDrates == null ? 0 : EURUSDrates.rate_buy,
								EURUSDSellRate = EURUSDrates == null ? 0 : EURUSDrates.rate_sell,
								USDRUBBuyRate = USDRUBrates == null ? 0 : USDRUBrates.rate_buy,
								USDRUBSellRate = USDRUBrates == null ? 0 : USDRUBrates.rate_sell,
								EURRUBBuyRate = EURRUBrates == null ? 0 : EURRUBrates.rate_buy,
								EURRUBSellRate = EURRUBrates == null ? 0 : EURRUBrates.rate_sell,
								BankId = bankId,
								CityId = city.Id,
								RequestId = requestId
							});
							await _currencyService.AddCurrencyAsync(newCurrency);
						}
						await SaveBestCurrencyAsync(tableForCount);
						await _requestService.CompleteRequestAsync(requestId);
					}
				}
				await _checkCurrency.CheckCurrencyAsync(mainBankId);
			}
		}

		public async Task<int> BankCheckOrSaveAsync(string bankName)
		{
			var getBank = await _bankService.GetBankByNameAsync(bankName);
			if (getBank != null)
			{
				return getBank.Id;
			}
			else
			{
				var addBank = new BankDto { BankName = bankName };
				var bankId = await _bankService.AddBankAsync(addBank);

				return bankId;
			}
		}

		public async Task<int> DepartmentChekOrSaveAsync(int? departmentId, string departmentName,string departmentAddress, int bankId, int cityId)
		{
		
			if (departmentId != null)
			{
				int id = (int)departmentId;
				var getDepartmentByExId = await _bankDepartmentService.GetBankDepartmentByExternalIdAsync(id);

				if (getDepartmentByExId != null)
					return getDepartmentByExId.Id;
			}			

			var getDepartmentByName = await _bankDepartmentService.GetBankDepartmentByNameAsync(departmentName);

			if (getDepartmentByName != null)
			{
				if (getDepartmentByName.ExternalDepartmentId == null && departmentId != null) {
					int id = (int)departmentId;
					getDepartmentByName.ExternalDepartmentId = id;
					await _bankDepartmentService.AddExternalIdAsync(getDepartmentByName);
					return getDepartmentByName.Id;
				}

				if (departmentId == null || getDepartmentByName.ExternalDepartmentId == departmentId)
					return getDepartmentByName.Id;
			}
		
			var addDepartment = new BankDepartmentDto
				{
				    DepartmentName = departmentName,
					DepartmentAddress = departmentAddress,
					ExternalDepartmentId = departmentId,
					BankId = bankId,
					CityId = cityId
				};

			var newDepartmentId = await _bankDepartmentService.AddBankDepartmentAsync(addDepartment);

				return newDepartmentId;
		}

		public async Task SaveBestCurrencyAsync(List<BestCurrencyDto> listcurrencies)
		{
			var tableIds = listcurrencies.Select(c => c.BankId).Distinct().ToList();

			foreach (var bankId in tableIds)
			{
				var bankcurrencies = listcurrencies.Where(bank => bank.BankId == bankId);			

				var bestBankCurrency = new BestCurrencyDto
				{
					USDBuyRate = GetMax(bankcurrencies.Select(usd => usd.USDBuyRate)),
					USDSaleRate = GetMin( (bankcurrencies.Where(usd => usd.USDSaleRate > 0)).Select(usd => usd.USDSaleRate)),
					EURBuyRate = GetMax(bankcurrencies.Select(eur => eur.EURBuyRate)),
					EURSaleRate = GetMin((bankcurrencies.Where(eur => eur.EURSaleRate > 0)).Select(eur => eur.EURSaleRate)),
					RUBBuyRate = GetMax(bankcurrencies.Select(rub => rub.RUBBuyRate)),
					RUBSaleRate = GetMin((bankcurrencies.Where(rub => rub.RUBSaleRate > 0)).Select(rub => rub.RUBSaleRate)),
					CNYBuyRate = GetMax(bankcurrencies.Select(cny => cny.CNYBuyRate)),
					CNYSellRate = GetMin((bankcurrencies.Where(cny => cny.CNYSellRate > 0)).Select(cny => cny.CNYSellRate)),
					EURUSDBuyRate = GetMax(bankcurrencies.Select(eurusd => eurusd.EURUSDBuyRate)),
					EURUSDSellRate = GetMin(bankcurrencies.Select(eurusd => eurusd.EURUSDSellRate)),
					USDRUBBuyRate = GetMax(bankcurrencies.Select(usdrub => usdrub.USDRUBBuyRate)),
					USDRUBSellRate = GetMin(bankcurrencies.Select(usdrub => usdrub.USDRUBSellRate)),
					EURRUBBuyRate = GetMax(bankcurrencies.Select(eurrub => eurrub.EURRUBBuyRate)),
					EURRUBSellRate = GetMin(bankcurrencies.Select(eurrub => eurrub.EURRUBSellRate)),
					BankId = bankId,
					CityId = bankcurrencies.Select(cityid => cityid.CityId).First(),
					RequestId = bankcurrencies.Select(r => r.RequestId).FirstOrDefault()
				};

				await _bestCurrencyService.AddCurrencyAsync(bestBankCurrency);
			}
		}

		private static double GetMax(IEnumerable<double> list)
		{
			if (list.Any())			
				return list.Max();

			else return 0;
		}

		private static double GetMin(IEnumerable<double> list)
		{
			if (list.Any())
				return list.Min();

			else return 0;
		}
	}
}
