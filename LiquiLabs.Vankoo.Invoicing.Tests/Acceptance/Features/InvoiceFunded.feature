@US07
Feature: Invoice funded
  As the invoicing service
  I want to record an AuctionFullyFunded event
  So that a published invoice reflects its funded state without processing duplicates twice

  Scenario: A published invoice becomes funded
    Given an invoice has been published for funding
    When the funding event is received
    Then the invoice is stored as FUNDED

  Scenario: A duplicate funding event is idempotent
    Given an invoice has been published for funding
    When the same funding event is received twice
    Then the invoice is stored as FUNDED
    And the duplicate funding event does not change the invoice update time

  Scenario: An invoice that was not published cannot be funded
    Given an invoice has passed consistency but has not been published
    When the funding event is attempted
    Then funding is rejected with InvalidInvoiceStateException
    And the invoice remains CONSISTENCY_PASSED
